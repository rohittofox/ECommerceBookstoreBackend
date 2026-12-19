# BookStore API

A beginner-friendly e-commerce backend for a bookstore, built with **ASP.NET Core Web API (C#)**, **Entity Framework Core** and **SQL Server Express**. Customers' orders reduce book stock automatically, and cancelling an order puts the books back.

## Table of contents

- [Technology stack](#technology-stack)
- [Project structure](#project-structure)
- [Architecture](#architecture)
- [Database schema](#database-schema)
- [Prerequisites](#prerequisites)
- [SQL Server setup](#sql-server-setup)
- [Running the database migrations](#running-the-database-migrations)
- [Running the application](#running-the-application)
- [API endpoints](#api-endpoints)
- [Error responses](#error-responses)
- [Business rules](#business-rules)
- [Current limitations](#current-limitations)

## Technology stack

| Area | Technology |
|---|---|
| Framework | ASP.NET Core Web API, .NET 10, C# (controllers) |
| Data access | Entity Framework Core 10 (SQL Server provider, code-first migrations) |
| Database | SQL Server Express (Windows Authentication) |
| API documentation | Built-in OpenAPI document + [Scalar](https://github.com/scalar/scalar) UI |
| Error format | RFC 9457 `ProblemDetails` (`application/problem+json`) |

NuGet packages: `Microsoft.AspNetCore.OpenApi`, `Microsoft.EntityFrameworkCore.SqlServer`, `Microsoft.EntityFrameworkCore.Design`, `Scalar.AspNetCore`.

## Project structure

```
BookStoreAPI/                          (repository root)
├── BookStoreAPI.slnx                  Solution (contains both projects below)
├── Directory.Build.props              Keeps the F# project from scanning src/ (prevents solution rebuild errors)
├── README.md
├── BookStoreAPI.fsproj, *.fs          Original F# project, kept untouched as an archive
└── src/BookStoreAPI/                  The C# Web API (this is the project to run)
    ├── Controllers/                   HTTP endpoints
    │   ├── BooksController.cs
    │   └── OrdersController.cs
    ├── Services/                      Business logic
    │   ├── IBookService.cs, BookService.cs
    │   ├── IOrderService.cs, OrderService.cs
    │   └── OrderResult.cs             Error codes/results returned by OrderService
    ├── DTOs/                          Request/response shapes (what the API sends and receives)
    ├── Models/                        Entities that map to database tables
    ├── Data/AppDbContext.cs           EF Core context, relationships, seed data
    ├── Migrations/                    EF Core migrations (generated)
    ├── Program.cs                     Dependency injection and middleware pipeline
    ├── appsettings.json               Connection string and logging
    └── BookStoreAPI.http              Sample requests for Visual Studio / VS Code
```

## Architecture

A simple layered design: each layer has one job and only talks to the layer below it.

```mermaid
flowchart LR
    C[Client] -->|JSON over HTTP| CT[Controller]
    CT -->|DTOs| S[Service]
    S -->|Entities| DB[AppDbContext]
    DB -->|SQL| SQL[(SQL Server Express)]
```

| Layer | Responsibility | Does not |
|---|---|---|
| **Controller** | Routing, input validation, mapping results to HTTP status codes | Contain business rules or touch the database |
| **DTO** | The public shape of requests and responses | Map to tables |
| **Service** | Business rules, transactions, mapping entities to DTOs | Know about HTTP |
| **Model (entity)** | One class per table, plus navigation properties | Get exposed directly by the API |
| **AppDbContext (EF Core)** | Table mapping, relationships, queries, saving | Contain business rules |

Services are registered as `Scoped` in [`Program.cs`](src/BookStoreAPI/Program.cs), so each HTTP request gets its own `AppDbContext` and services.

## Database schema

Database name: `BookStoreDb`.

### Books

| Column | Type | Notes |
|---|---|---|
| `Id` | int | Primary key, identity |
| `Title` | nvarchar(200) | Required |
| `Author` | nvarchar(150) | Required |
| `Description` | nvarchar(2000) | Optional (NULL allowed) |
| `Price` | decimal(10,2) | Required, 0.01 to 100000 |
| `Stock` | int | Required, 0 to 1,000,000 |
| `Category` | nvarchar(100) | Required, indexed |

### Orders

| Column | Type | Notes |
|---|---|---|
| `Id` | int | Primary key, identity |
| `CustomerName` | nvarchar(150) | Required |
| `OrderDate` | datetime2 | Set by the server (UTC) |
| `TotalAmount` | decimal(12,2) | Calculated by the server |
| `Status` | nvarchar(20) | `Pending`, `Paid`, `Shipped`, `Delivered`, `Cancelled` (stored as text) |

### OrderItems

| Column | Type | Notes |
|---|---|---|
| `Id` | int | Primary key, identity |
| `OrderId` | int | Foreign key to `Orders.Id` (**cascade delete**) |
| `BookId` | int | Foreign key to `Books.Id` (**restrict delete**) |
| `Quantity` | int | 1 or more |
| `UnitPrice` | decimal(10,2) | The book's price **at the time of the order** |

### Relationships

```mermaid
erDiagram
    Books ||--o{ OrderItems : "appears in"
    Orders ||--|{ OrderItems : "contains"
    Books {
        int Id PK
        string Title
        string Author
        string Description
        decimal Price
        int Stock
        string Category
    }
    Orders {
        int Id PK
        string CustomerName
        datetime OrderDate
        decimal TotalAmount
        string Status
    }
    OrderItems {
        int Id PK
        int OrderId FK
        int BookId FK
        int Quantity
        decimal UnitPrice
    }
```

- **Order → OrderItems: one-to-many.** An order has one or more items. Deleting an order row also deletes its items.
- **Book → OrderItems: one-to-many.** A book can appear in many order items. A book that is referenced by any order item cannot be deleted.
- **Book ↔ Order: many-to-many**, resolved through `OrderItems`.
- `UnitPrice` is copied from the book when the order is placed, so later price changes never alter old orders.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server Express (or any SQL Server instance) and Windows Authentication
- EF Core command-line tool:
  ```powershell
  dotnet tool install --global dotnet-ef
  ```
  (use `dotnet tool update --global dotnet-ef` if it is already installed)
- Optional: Visual Studio 2022 or later, or VS Code

## SQL Server setup

The connection string is in [`src/BookStoreAPI/appsettings.json`](src/BookStoreAPI/appsettings.json):

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.\\SQLEXPRESS;Database=BookStoreDb;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

- `.\SQLEXPRESS` is the default SQL Server Express instance on the local machine. Change it if your instance has a different name.
- `Trusted_Connection=True` uses your Windows account. **No username or password is stored in the code.**
- `TrustServerCertificate=True` is for local development only. Remove it for a production server that has a trusted certificate.
- You don't create the database yourself. The migrations create `BookStoreDb` for you.
- To use different settings without editing the file, set the environment variable `ConnectionStrings__DefaultConnection`.

## Running the database migrations

Run these from the **`src/BookStoreAPI`** folder (the C# project). Running `dotnet ef` from the repository root picks up the F# project by mistake.

```powershell
cd src/BookStoreAPI
dotnet ef database update
```

This creates the database if needed and applies both migrations:

| Migration | What it does |
|---|---|
| `InitialCreate` | Creates the `Books`, `Orders` and `OrderItems` tables, keys and indexes |
| `SeedBooks` | Inserts 8 sample books |

If you change an entity later, create a new migration and apply it:

```powershell
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

## Running the application

```powershell
dotnet run --project src/BookStoreAPI --launch-profile http
```

The API listens on **http://localhost:5071** (the `https` profile also uses https://localhost:7200).

In Visual Studio, set `BookStoreAPI` (the C# project, under the `src` solution folder) as the startup project.

Build everything from the repository root with `dotnet build BookStoreAPI.slnx`.

### Try the API in the browser (Scalar)

With the app running in the **Development** environment (the default for the launch profiles), open:

| URL | What it is |
|---|---|
| http://localhost:5071/scalar | Interactive API documentation. Pick an endpoint, click **Test Request**, then **Send**. |
| http://localhost:5071/openapi/v1.json | The raw OpenAPI document |

Scalar and the OpenAPI document are only available in Development. They return 404 in Production.

You can also use the ready-made requests in [`BookStoreAPI.http`](src/BookStoreAPI/BookStoreAPI.http).

## API endpoints

All request and response bodies are JSON with camelCase property names. Order status is always sent and received as **text** (for example `"Paid"`).

| Method | Route | Purpose | Success |
|---|---|---|---|
| GET | `/api/books` | List books (search, category filter, paging) | 200 |
| GET | `/api/books/{id}` | Get one book | 200 |
| POST | `/api/books` | Create a book | 201 |
| PUT | `/api/books/{id}` | Replace a book | 204 |
| DELETE | `/api/books/{id}` | Delete a book | 204 |
| GET | `/api/orders` | List orders (status filter, paging) | 200 |
| GET | `/api/orders/{id}` | Get one order with its books | 200 |
| POST | `/api/orders` | Place an order | 201 |
| PATCH | `/api/orders/{id}/status` | Change the order status | 204 |
| DELETE | `/api/orders/{id}` | Cancel an order and restore stock | 204 |

### Books

#### `GET /api/books`

Query parameters (all optional):

| Parameter | Default | Description |
|---|---|---|
| `search` | | Books whose **title contains** this text (not case-sensitive) |
| `category` | | Books in exactly this category |
| `pageNumber` | 1 | 1 or greater |
| `pageSize` | 10 | 1 to 50 |

Example: `GET /api/books?search=code&category=Programming&pageNumber=1&pageSize=10`

Response `200 OK`:

```json
{
  "items": [
    {
      "id": 1,
      "title": "Clean Code",
      "author": "Robert C. Martin",
      "description": "A handbook of agile software craftsmanship.",
      "price": 33.99,
      "stock": 25,
      "category": "Programming"
    }
  ],
  "pageNumber": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1
}
```

Books are ordered by title.

#### `GET /api/books/{id}`

Response `200 OK`: a single book object like the one above. `404 Not Found` if the book does not exist.

#### `POST /api/books`

Request:

```json
{
  "title": "Refactoring",
  "author": "Martin Fowler",
  "description": "Improving the design of existing code.",
  "price": 42.00,
  "stock": 15,
  "category": "Programming"
}
```

Response `201 Created` (with a `Location` header pointing to the new book):

```json
{
  "id": 9,
  "title": "Refactoring",
  "author": "Martin Fowler",
  "description": "Improving the design of existing code.",
  "price": 42.00,
  "stock": 15,
  "category": "Programming"
}
```

| Field | Rule |
|---|---|
| `title` | Required, up to 200 characters |
| `author` | Required, up to 150 characters |
| `description` | Optional, up to 2000 characters |
| `price` | 0.01 to 100000 |
| `stock` | 0 to 1,000,000 |
| `category` | Required, up to 100 characters |

#### `PUT /api/books/{id}`

The body has the same fields and rules as `POST`. All fields are sent (this replaces the book). Response: `204 No Content`, or `404 Not Found`.

#### `DELETE /api/books/{id}`

Response: `204 No Content`, `404 Not Found`, or `409 Conflict` if the book is part of an existing order:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Book cannot be deleted",
  "status": 409,
  "detail": "This book is part of existing orders. Set its stock to 0 instead.",
  "traceId": "0HNQSQOG71KJV:00000001"
}
```

### Orders

#### `POST /api/orders`

The client sends only **which books** and **how many**. Prices, total, date and status are set by the server.

Request:

```json
{
  "customerName": "Jane Doe",
  "items": [
    { "bookId": 1, "quantity": 2 },
    { "bookId": 4, "quantity": 1 }
  ]
}
```

Response `201 Created` (with a `Location` header):

```json
{
  "id": 1,
  "customerName": "Jane Doe",
  "orderDate": "2026-12-18T07:09:52.6069424",
  "totalAmount": 82.97,
  "status": "Pending",
  "items": [
    { "bookId": 1, "bookTitle": "Clean Code", "quantity": 2, "unitPrice": 33.99, "lineTotal": 67.98 },
    { "bookId": 4, "bookTitle": "Dune", "quantity": 1, "unitPrice": 14.99, "lineTotal": 14.99 }
  ]
}
```

| Field | Rule |
|---|---|
| `customerName` | Required, up to 150 characters |
| `items` | 1 to 50 lines |
| `items[].bookId` | A positive number of an existing book |
| `items[].quantity` | 1 to 1000 |

Error responses:

| Status | When |
|---|---|
| 400 | Validation failure, or a `bookId` that does not exist |
| 409 | Not enough stock for one or more books |

Insufficient stock example (`409 Conflict`):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Insufficient stock",
  "status": 409,
  "detail": "Insufficient stock for: 'A Game of Thrones' (requested 1, available 0).",
  "traceId": "0HNQSQOG71KK0:00000001"
}
```

#### `GET /api/orders`

Query parameters (all optional):

| Parameter | Default | Description |
|---|---|---|
| `status` | | `Pending`, `Paid`, `Shipped`, `Delivered` or `Cancelled` |
| `pageNumber` | 1 | 1 or greater |
| `pageSize` | 10 | 1 to 50 |

Response `200 OK`: the same paged structure as books (`items`, `pageNumber`, `pageSize`, `totalCount`, `totalPages`), where each item is an order object like the one above. Newest orders come first.

#### `GET /api/orders/{id}`

Response `200 OK`: one order with its items. `404 Not Found` if it does not exist.

#### `PATCH /api/orders/{id}/status`

Request:

```json
{ "status": "Paid" }
```

Response: `204 No Content`.

| Status | When |
|---|---|
| 400 | `status` missing or not one of the five valid values |
| 404 | Order does not exist |
| 409 | The change is not allowed from the current status |

Invalid transition example (`409 Conflict`):

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.10",
  "title": "Invalid status change",
  "status": 409,
  "detail": "Cannot change order 2 from Pending to Delivered. Allowed next statuses: Paid, Cancelled.",
  "traceId": "0HNQSQOG71KK2:00000001"
}
```

#### `DELETE /api/orders/{id}`

Cancels the order and returns its books to stock. The order record is **kept** with status `Cancelled`. Response: `204 No Content`, `404 Not Found`, or `409 Conflict` if the order is Shipped, Delivered or already Cancelled.

## Error responses

Every error uses the `application/problem+json` format and includes a `traceId` that you can find in the server logs.

**Validation error (400)** lists each invalid field. Field names are camelCase and match the JSON you sent:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "price": ["Price must be between 0.01 and 100000."],
    "stock": ["Stock must be between 0 and 1,000,000."],
    "title": ["The Title field is required."]
  },
  "traceId": "0HNQSQJQRC5QI:00000001"
}
```

Malformed JSON, a wrong data type, or an unknown status text also returns a 400 with a clear message under `$` or `$.fieldName`, for example `"$.status": ["The value has the wrong type or is not an allowed value."]`.

**Unexpected error (500)** is caught by the global exception handler. It is logged on the server, and the client only sees a generic message, never a stack trace or SQL details:

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "An error occurred while processing your request.",
  "status": 500,
  "traceId": "0HNQSQNEITAKS:00000001"
}
```

Unknown URLs (404) and wrong HTTP methods (405) also return `ProblemDetails`.

| Status | Meaning in this API |
|---|---|
| 200 / 201 / 204 | Success (OK / Created / No Content) |
| 400 | Invalid input, or an ordered book does not exist |
| 404 | Book or order not found, or unknown URL |
| 405 | Wrong HTTP method for the URL |
| 409 | Business-rule conflict (stock, status change, book already ordered) |
| 500 | Unexpected server or database failure |

## Business rules

**Placing an order**

1. The customer name is required and an order needs at least one item.
2. Every book must exist, or the order is rejected (400).
3. Every book must have enough stock, or the order is rejected (409). The message lists which books are short.
4. If the same book appears twice in one request, the quantities are added together before the stock check.
5. The unit price always comes from the database (a price sent by the client is ignored) and is saved in `OrderItems.UnitPrice`.
6. `TotalAmount` is calculated on the server, and the order starts as `Pending`.
7. Stock is reduced as part of the same **database transaction** that saves the order. If anything fails, nothing is saved and no stock changes.
8. Stock is reduced with `UPDATE ... WHERE Stock >= quantity`, so two customers cannot both buy the last copy.

**Order status lifecycle**

```mermaid
stateDiagram-v2
    [*] --> Pending: order placed
    Pending --> Paid
    Pending --> Cancelled
    Paid --> Shipped
    Paid --> Cancelled
    Shipped --> Delivered
    Delivered --> [*]
    Cancelled --> [*]
```

| From | Allowed next status |
|---|---|
| Pending | Paid, Cancelled |
| Paid | Shipped, Cancelled |
| Shipped | Delivered |
| Delivered | none |
| Cancelled | none |

**Cancelling**

- Only Pending and Paid orders can be cancelled. Shipped and Delivered orders cannot.
- Cancelling restores the stock of every item, inside one transaction.
- Cancelling twice is rejected (409), so stock is never restored twice, even when several cancel requests arrive at the same moment.

**Books**

- A book that appears in any order cannot be deleted (409). Set its stock to 0 instead.
- Price must be between 0.01 and 100000, and stock between 0 and 1,000,000.

## Current limitations

- **No authentication or authorization.** Anyone who can reach the API can create books, view every order and cancel any order.
- **No customer accounts.** An order only stores a customer name, with no email or shipping address.
- **No payment processing.** `Paid` is just a status that a client sets with the PATCH endpoint.
- **No concurrency control on book edits.** Two simultaneous `PUT` requests overwrite each other, and an edit to `stock` can be lost if an order is placed at the same moment. Stock changes made by orders are protected.
- **Duplicate titles are allowed.** There is no unique field such as an ISBN.
- **Orders are never deleted.** Cancelling keeps the record. There are no endpoints to edit an order's items or customer name.
- **Basic paging only.** There is no sorting option. Books are ordered by title and orders by newest first.
- **No automated tests.** The API was tested manually against SQL Server.
- **Development-oriented settings.** `TrustServerCertificate=True` and the local SQL Express connection string are for development. Change both before deploying.
- **The original F# project** is still in the solution (under `FSharp-Archive`) and is unused.
