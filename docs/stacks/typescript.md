# CAPSULE in TypeScript / Node.js

This document translates the CAPSULE pattern to TypeScript. The boundaries, folder structure, and agent rules are identical to the [C# example](../example.md) — only the language constructs change.

> Stack: TypeScript, Node.js, Express (or Fastify/Hono), Drizzle ORM (or Prisma/TypeORM), Zod for validation.

---

## Folder Structure

```
/features
  /order-processing
    /api
      order.routes.ts
    /application
      create-order.command.ts
      create-order.handler.ts
    /domain
      order.ts
      order-item.ts
    /validation
      create-order.validator.ts
    /data
      order.repository.ts
      /migrations
        0001_create_orders_table.sql
    /contracts
      order.repository.interface.ts    ← capsule-local, never exported outside
    /tests
      create-order.handler.test.ts
      create-order.validator.test.ts
    capsule.ts                          ← the single public entry point
```

---

## Domain

```typescript
// /features/order-processing/domain/order-item.ts
export interface OrderItem {
  sku: string;
  quantity: number;
  unitPrice: number;
}

// /features/order-processing/domain/order.ts
import type { OrderItem } from './order-item';

export type OrderStatus = 'Pending' | 'Confirmed' | 'Cancelled';

export interface Order {
  id: string;
  customerId: string;
  status: OrderStatus;
  items: OrderItem[];
  total: number;
  createdAt: Date;
}

export function createOrder(customerId: string, items: OrderItem[]): Order {
  if (!customerId?.trim()) throw new Error('customerId is required');
  if (items.length === 0) throw new Error('Order must have at least one item');

  const total = items.reduce((sum, i) => sum + i.quantity * i.unitPrice, 0);

  return {
    id: crypto.randomUUID(),
    customerId,
    status: 'Pending',
    items,
    total,
    createdAt: new Date(),
  };
}
```

---

## Capsule-Local Contract (Repository Interface)

```typescript
// /features/order-processing/contracts/order.repository.interface.ts
// Internal to this capsule only. Never imported from outside.
import type { Order } from '../domain/order';

export interface IOrderRepository {
  add(order: Order): Promise<void>;
  getById(id: string): Promise<Order | null>;
}
```

---

## Application Layer (Command + Handler)

```typescript
// /features/order-processing/application/create-order.command.ts
export interface CreateOrderCommand {
  customerId: string;
  items: Array<{ sku: string; quantity: number; unitPrice: number }>;
}

// /features/order-processing/application/create-order.handler.ts
import type { IOrderRepository } from '../contracts/order.repository.interface';
import type { IEventPublisher } from '../../../shared/infrastructure/messaging/event-publisher.interface';
import type { ICurrentUser } from '../../../shared/contracts/interfaces/current-user.interface';
import type { OrderCreatedEvent } from '../../../shared/contracts/events/order-created.event';
import { createOrder } from '../domain/order';
import type { CreateOrderCommand } from './create-order.command';

export class CreateOrderHandler {
  constructor(
    private readonly repository: IOrderRepository,
    private readonly publisher: IEventPublisher,
    private readonly currentUser: ICurrentUser,
  ) {}

  async handle(command: CreateOrderCommand): Promise<string> {
    if (!this.currentUser.isInRole('OrderManager')) {
      throw new ForbiddenError('OrderManager role required');
    }

    const order = createOrder(command.customerId, command.items);
    await this.repository.add(order);

    const event: OrderCreatedEvent = {
      orderId: order.id,
      customerId: order.customerId,
      total: order.total,
      occurredAt: order.createdAt,
    };
    await this.publisher.publish(event);

    return order.id;
  }
}
```

---

## Shared Contract (Published Event)

```typescript
// /shared/contracts/events/order-created.event.ts

/**
 * Published by: order-processing
 * Consumed by: billing-engine, notification-service, reporting-analytics
 */
export interface OrderCreatedEvent {
  orderId: string;
  customerId: string;
  total: number;
  occurredAt: Date;
}
```

---

## Validation

```typescript
// /features/order-processing/validation/create-order.validator.ts
import { z } from 'zod';

export const createOrderSchema = z.object({
  customerId: z.string().min(1, 'customerId is required'),
  items: z
    .array(
      z.object({
        sku: z.string().min(1),
        quantity: z.number().int().positive('Quantity must be greater than zero'),
        unitPrice: z.number().positive('Unit price must be greater than zero'),
      }),
    )
    .min(1, 'Order must contain at least one item'),
});

export type CreateOrderInput = z.infer<typeof createOrderSchema>;
```

---

## API Route

```typescript
// /features/order-processing/api/order.routes.ts
import { Router } from 'express';
import type { CreateOrderHandler } from '../application/create-order.handler';
import { createOrderSchema } from '../validation/create-order.validator';

export function createOrderRouter(handler: CreateOrderHandler): Router {
  const router = Router();

  router.post('/orders', async (req, res) => {
    const parsed = createOrderSchema.safeParse(req.body);
    if (!parsed.success) {
      return res.status(422).json({ errors: parsed.error.flatten().fieldErrors });
    }

    const orderId = await handler.handle(parsed.data);
    return res.status(201).json({ orderId });
  });

  return router;
}
```

---

## Data Layer

```typescript
// /features/order-processing/data/order.repository.ts
import type { IOrderRepository } from '../contracts/order.repository.interface';
import type { Order } from '../domain/order';
import type { Database } from '../../../shared/infrastructure/database';

export class OrderRepository implements IOrderRepository {
  constructor(private readonly db: Database) {}

  async add(order: Order): Promise<void> {
    await this.db.transaction(async (trx) => {
      await trx.insert('orders').values({
        id: order.id,
        customer_id: order.customerId,
        status: order.status,
        created_at: order.createdAt,
      });
      for (const item of order.items) {
        await trx.insert('order_items').values({
          order_id: order.id,
          sku: item.sku,
          quantity: item.quantity,
          unit_price: item.unitPrice,
        });
      }
    });
  }

  async getById(id: string): Promise<Order | null> {
    return this.db.query('orders').where('id', id).first() ?? null;
  }
}
```

---

## Capsule Entry Point

```typescript
// /features/order-processing/capsule.ts
// This is the ONLY file other modules may import from this capsule.
import type { Application } from 'express';
import type { Database } from '../../shared/infrastructure/database';
import type { IEventPublisher } from '../../shared/infrastructure/messaging/event-publisher.interface';
import type { ICurrentUser } from '../../shared/contracts/interfaces/current-user.interface';
import { OrderRepository } from './data/order.repository';
import { CreateOrderHandler } from './application/create-order.handler';
import { createOrderRouter } from './api/order.routes';

/**
 * OrderProcessing capsule.
 *
 * Public surface:
 *   HTTP:   POST /orders
 *   Events: OrderCreatedEvent (publishes)
 */
export function registerOrderProcessing(
  app: Application,
  deps: { db: Database; publisher: IEventPublisher; currentUser: ICurrentUser },
): void {
  const repository = new OrderRepository(deps.db);
  const handler = new CreateOrderHandler(repository, deps.publisher, deps.currentUser);
  const router = createOrderRouter(handler);
  app.use(router);
}
```

```typescript
// app.ts (host application)
import { registerOrderProcessing } from './features/order-processing/capsule';

registerOrderProcessing(app, { db, publisher, currentUser });
```

---

## Tests

```typescript
// /features/order-processing/tests/create-order.handler.test.ts
import { describe, it, expect, vi } from 'vitest';
import { CreateOrderHandler } from '../application/create-order.handler';

describe('CreateOrderHandler', () => {
  const makeHandler = (overrides?: Partial<{ isOrderManager: boolean }>) => {
    const repository = { add: vi.fn(), getById: vi.fn() };
    const publisher = { publish: vi.fn() };
    const currentUser = {
      userId: 'user-1',
      tenantId: 'tenant-1',
      roles: [],
      isInRole: vi.fn().mockReturnValue(overrides?.isOrderManager ?? true),
    };
    return { handler: new CreateOrderHandler(repository, publisher, currentUser), repository, publisher };
  };

  it('publishes OrderCreatedEvent on success', async () => {
    const { handler, publisher } = makeHandler();

    await handler.handle({
      customerId: 'customer-1',
      items: [{ sku: 'SKU-001', quantity: 2, unitPrice: 49.99 }],
    });

    expect(publisher.publish).toHaveBeenCalledWith(
      expect.objectContaining({ customerId: 'customer-1', total: 99.98 }),
    );
  });

  it('throws ForbiddenError when caller is not OrderManager', async () => {
    const { handler } = makeHandler({ isOrderManager: false });

    await expect(
      handler.handle({ customerId: 'customer-1', items: [{ sku: 'SKU-001', quantity: 1, unitPrice: 10 }] }),
    ).rejects.toThrow('OrderManager role required');
  });
});
```

---

## Key Translation Table

| C# concept | TypeScript equivalent |
|---|---|
| `using Features.OrderProcessing` | `import from './features/order-processing/capsule'` |
| `IServiceCollection` DI container | Manual constructor injection via `capsule.ts` |
| `IServiceCollection.AddScoped<>` | `new OrderRepository(db)` in `capsule.ts` |
| `[Obsolete]` | `@deprecated` JSDoc tag |
| `NuGet` package | `npm` package |
| `NetArchTest` boundary enforcement | `dependency-cruiser` (see `tooling/`) |
| `.cs` file | `.ts` file |
| `record` / `class` | `interface` / `class` |

The boundary rules, folder layout, agent tier prompts, and contract patterns are **identical**. Only the syntax changes.
