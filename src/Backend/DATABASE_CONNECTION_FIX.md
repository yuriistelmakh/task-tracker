# Виправлення проблеми з Connection Pool

## Проблема
```
System.InvalidOperationException: Timeout expired. The timeout period elapsed prior to obtaining a connection from the pool.
```

Ця помилка виникає, коли всі підключення з пулу SQL Server використані і не повертаються назад.

## Причини
1. **UnitOfWork не завжди Dispose'ється** - у багатьох обробниках створюється `var uow = _unitOfWorkFactory.Create()` без `using` statement
2. **Connection String не має налаштувань пулу** - використовуються default значення (Max Pool Size = 100)

## Рішення

### 1. Оновити Connection String (ТЕРМІНОВЕ)

У вашому `secrets.json` або де зберігається Connection String, додайте параметри пулу:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=your_server;Database=TaskTracker;User Id=your_user;Password=your_password;TrustServerCertificate=True;Max Pool Size=200;Min Pool Size=5;Connection Timeout=30;Pooling=true;"
  }
}
```

**Параметри:**
- `Max Pool Size=200` - максимум 200 підключень (збільшено з default 100)
- `Min Pool Size=5` - мінімум 5 підключень завжди в пулі
- `Connection Timeout=30` - timeout для отримання з'єднання
- `Pooling=true` - увімкнути пулінг (default, але краще явно вказати)

### 2. Виправити всі обробники для використання `using` (КРИТИЧНО)

**Було:**
```csharp
public async Task<Result<CommentDto>> Handle(CreateCommentCommand request, CancellationToken cancellationToken)
{
    var uow = _unitOfWorkFactory.Create();
    
    // ... робота з UoW
    
    uow.Commit();
    
    return Result<CommentDto>.Success(result);
}
```

**Має бути:**
```csharp
public async Task<Result<CommentDto>> Handle(CreateCommentCommand request, CancellationToken cancellationToken)
{
    using var uow = _unitOfWorkFactory.Create();
    
    // ... робота з UoW
    
    uow.Commit();
    
    return Result<CommentDto>.Success(result);
}
```

### 3. Список файлів для виправлення

Всі CommandHandler та QueryHandler файли в папці `TaskTracker.Application\Features\`, які використовують `IUnitOfWorkFactory`.

Пошук: `var uow = _unitOfWorkFactory.Create();` ? замінити на `using var uow = _unitOfWorkFactory.Create();`

## Термінові дії

1. ? Оновити Connection String з параметрами пулу
2. ?? Додати `using` до всіх створень UnitOfWork
3. ?? Перезапустити додаток

## Альтернативне рішення (краще для майбутнього)

Створити MediatR Pipeline Behavior, який автоматично управлятиме життєвим циклом UnitOfWork:

```csharp
public class UnitOfWorkBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly IUnitOfWorkFactory _factory;
    
    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        using var uow = _factory.Create();
        var response = await next();
        uow.Commit();
        return response;
    }
}
```
