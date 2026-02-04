# BBC Communication Patterns

## Problema

Le Black Box devono comunicare, ma ci sono diversi pattern di comunicazione:

| Pattern | Esempio | Caratteristica |
|---------|---------|----------------|
| Fire-and-forget | "Ordine creato" | Emittente non aspetta risposta |
| Request-Response | "Quanti in stock?" → "42" | Emittente aspetta risposta |
| Targeted | "Notifica a user X" | Destinatario specifico |
| Session-aware | SignalR connection | Contesto di connessione |
| Bidirectional | WebSocket chat | Stream in entrambe direzioni |

## Interfacce Base Comuni

```csharp
public interface IMessage
{
    string MessageId { get; }
    DateTime Timestamp { get; }
}

public interface IMessageSource
{
    string SourceId { get; }
}
```

---

## Proposta 1: Correlation ID + Reply Channel

### Concetto

Estende IMessage con campi per correlare request→response e specificare dove rispondere.

### Interfacce

```csharp
public interface ICorrelatedMessage : IMessage
{
    string? CorrelationId { get; }   // collega request→response
    string? ReplyTo { get; }         // "indirizzo" dove rispondere
}

public interface INotifier<TMessage> where TMessage : ICorrelatedMessage
{
    Task NotifyAsync(TMessage message, CancellationToken ct = default);
}
```

### Esempio Uso

```csharp
// Box A manda request
public class OrderBox
{
    private readonly INotifier<GetOrderStatusRequest> _requestNotifier;
    private readonly IMessageHandler<OrderStatusResponse> _responseHandler;
    
    public async Task CheckStatus(string orderId)
    {
        var correlationId = Guid.NewGuid().ToString();
        
        // Registra handler per risposta
        _responseHandler.OnMessage(correlationId, response => 
        {
            Console.WriteLine($"Status: {response.Status}");
        });
        
        // Manda request
        await _requestNotifier.NotifyAsync(new GetOrderStatusRequest(
            MessageId: Guid.NewGuid().ToString(),
            Timestamp: DateTime.UtcNow,
            CorrelationId: correlationId,
            ReplyTo: "order-box-inbox",
            OrderId: orderId
        ));
    }
}

// Box B risponde
public class ShippingBox : IMessageHandler<GetOrderStatusRequest>
{
    private readonly INotifier<OrderStatusResponse> _notifier;
    
    public async Task Handle(GetOrderStatusRequest request)
    {
        var status = await GetStatus(request.OrderId);
        
        // Risponde usando CorrelationId e ReplyTo
        await _notifier.NotifyAsync(new OrderStatusResponse(
            MessageId: Guid.NewGuid().ToString(),
            Timestamp: DateTime.UtcNow,
            CorrelationId: request.CorrelationId,  // stesso!
            ReplyTo: null,  // è già risposta
            Status: status
        ));
    }
}
```

### Transport Implementation

```csharp
// RabbitMQ implementation
public class RabbitMQNotifier<T> : INotifier<T> where T : ICorrelatedMessage
{
    public async Task NotifyAsync(T message, CancellationToken ct)
    {
        var routingKey = message.ReplyTo ?? typeof(T).Name;
        
        var props = _channel.CreateBasicProperties();
        props.CorrelationId = message.CorrelationId;
        props.ReplyTo = message.ReplyTo;
        
        _channel.BasicPublish(exchange, routingKey, props, Serialize(message));
    }
}
```

### Pro e Contro

| Pro | Contro |
|-----|--------|
| BB resta pura | Async, devi gestire timeout |
| Pattern standard (AMQP) | Matching correlation manuale |
| Funziona con qualsiasi transport | Più codice boilerplate |
| Scalabile | Response può perdersi |

### Quando Usare

- Comunicazione inter-service (microservices)
- Quando non puoi permetterti accoppiamento temporale
- Sistemi event-driven puri

---

## Proposta 2: IRequester per Request-Response

### Concetto

Interfaccia separata per request-response sincrono (async/await ma semanticamente sincrono).

### Interfacce

```csharp
// Marker per request che aspetta response
public interface IRequest<TResponse> : IMessage
{
}

// Fire-and-forget (esistente)
public interface INotifier<TMessage> where TMessage : IMessage
{
    Task NotifyAsync(TMessage message, CancellationToken ct = default);
}

// Request-Response (nuovo)
public interface IRequester<TRequest, TResponse> 
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> RequestAsync(TRequest request, CancellationToken ct = default);
    Task<TResponse> RequestAsync(TRequest request, TimeSpan timeout, CancellationToken ct = default);
}
```

### Esempio Uso

```csharp
// Definizione messaggi
public record GetStockRequest(
    string MessageId,
    DateTime Timestamp,
    string ProductId
) : IRequest<StockResponse>;

public record StockResponse(
    string MessageId,
    DateTime Timestamp,
    string ProductId,
    int Available,
    int Reserved
) : IMessage;

// Box usa IRequester
public class OrderBox
{
    private readonly IRequester<GetStockRequest, StockResponse> _stockRequester;
    private readonly INotifier<OrderCreated> _orderNotifier;
    
    public async Task<Order> CreateOrder(List<OrderItem> items)
    {
        // Request-Response: aspetta risposta
        foreach (var item in items)
        {
            var stock = await _stockRequester.RequestAsync(
                new GetStockRequest(
                    Guid.NewGuid().ToString(),
                    DateTime.UtcNow,
                    item.ProductId
                ),
                timeout: TimeSpan.FromSeconds(5)
            );
            
            if (stock.Available < item.Quantity)
                throw new InsufficientStockException(item.ProductId);
        }
        
        var order = new Order(items);
        
        // Fire-and-forget: non aspetta
        await _orderNotifier.NotifyAsync(new OrderCreated(
            Guid.NewGuid().ToString(),
            DateTime.UtcNow,
            order.Id
        ));
        
        return order;
    }
}

// Box che risponde implementa handler
public class InventoryBox : IRequestHandler<GetStockRequest, StockResponse>
{
    public async Task<StockResponse> Handle(GetStockRequest request, CancellationToken ct)
    {
        var stock = await _repository.GetStock(request.ProductId);
        
        return new StockResponse(
            Guid.NewGuid().ToString(),
            DateTime.UtcNow,
            request.ProductId,
            stock.Available,
            stock.Reserved
        );
    }
}
```

### Transport Implementation

```csharp
// InMemory per test
public class InMemoryRequester<TReq, TRes> : IRequester<TReq, TRes>
    where TReq : IRequest<TRes>
{
    private readonly IRequestHandler<TReq, TRes> _handler;
    
    public async Task<TResponse> RequestAsync(TReq request, CancellationToken ct)
    {
        return await _handler.Handle(request, ct);
    }
}

// RabbitMQ RPC
public class RabbitMQRequester<TReq, TRes> : IRequester<TReq, TRes>
    where TReq : IRequest<TRes>
{
    public async Task<TRes> RequestAsync(TReq request, TimeSpan timeout, CancellationToken ct)
    {
        var correlationId = Guid.NewGuid().ToString();
        var replyQueue = $"reply.{correlationId}";
        
        var tcs = new TaskCompletionSource<TRes>();
        
        // Setup reply listener
        _channel.BasicConsume(replyQueue, autoAck: true, consumer: (model, ea) =>
        {
            if (ea.BasicProperties.CorrelationId == correlationId)
                tcs.SetResult(Deserialize<TRes>(ea.Body));
        });
        
        // Send request
        var props = _channel.CreateBasicProperties();
        props.CorrelationId = correlationId;
        props.ReplyTo = replyQueue;
        
        _channel.BasicPublish(exchange, typeof(TReq).Name, props, Serialize(request));
        
        // Wait with timeout
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(timeout);
        
        return await tcs.Task.WaitAsync(cts.Token);
    }
}
```

### Pro e Contro

| Pro | Contro |
|-----|--------|
| API chiara e tipizzata | Accoppiamento temporale |
| Facile da usare (async/await) | Timeout da gestire |
| Compile-time type safety | Non scala come fire-and-forget |
| Familiare per sviluppatori | Blocking (anche se async) |

### Quando Usare

- Query dirette ad altra Box
- Quando DEVI avere risposta per continuare
- Operazioni CRUD semplici
- Validazioni cross-box

---

## Proposta 3: ISession per SignalR/WebSocket

### Concetto

Modella il contesto di connessione per comunicazione targeted e real-time.

### Interfacce

```csharp
// Rappresenta una connessione/sessione
public interface ISession
{
    string SessionId { get; }                    // ConnectionId SignalR
    string? UserId { get; }                      // se autenticato
    IReadOnlyDictionary<string, object> Items { get; }  // metadata
    bool IsConnected { get; }
}

// Session factory (per creare/recuperare sessioni)
public interface ISessionManager
{
    ISession? GetSession(string sessionId);
    ISession? GetSessionByUser(string userId);
    IEnumerable<ISession> GetSessionsInGroup(string groupId);
    Task AddToGroupAsync(ISession session, string groupId);
    Task RemoveFromGroupAsync(ISession session, string groupId);
}

// Notifier che può targetizzare
public interface ITargetedNotifier<TMessage> where TMessage : IMessage
{
    // Broadcast a tutti
    Task BroadcastAsync(TMessage message, CancellationToken ct = default);
    
    // A sessione specifica
    Task SendToSessionAsync(TMessage message, string sessionId, CancellationToken ct = default);
    Task SendToSessionAsync(TMessage message, ISession session, CancellationToken ct = default);
    
    // A user specifico (tutte le sue sessioni)
    Task SendToUserAsync(TMessage message, string userId, CancellationToken ct = default);
    
    // A gruppo
    Task SendToGroupAsync(TMessage message, string groupId, CancellationToken ct = default);
    
    // A tutti tranne...
    Task BroadcastExceptAsync(TMessage message, ISession except, CancellationToken ct = default);
}
```

### Esempio Uso

```csharp
// Messaggi
public record ChatMessage(
    string MessageId,
    DateTime Timestamp,
    string SenderId,
    string Text,
    string RoomId
) : IMessage;

public record UserJoinedRoom(
    string MessageId,
    DateTime Timestamp,
    string UserId,
    string RoomId
) : IMessage;

// Chat Box con session awareness
public class ChatBox
{
    private readonly ITargetedNotifier<ChatMessage> _chatNotifier;
    private readonly ITargetedNotifier<UserJoinedRoom> _presenceNotifier;
    private readonly ISessionManager _sessions;
    
    public async Task JoinRoom(ISession session, string roomId)
    {
        await _sessions.AddToGroupAsync(session, roomId);
        
        // Notifica tutti nella room (tranne chi è entrato)
        await _presenceNotifier.BroadcastExceptAsync(
            new UserJoinedRoom(
                Guid.NewGuid().ToString(),
                DateTime.UtcNow,
                session.UserId!,
                roomId
            ),
            except: session
        );
    }
    
    public async Task SendMessage(ISession sender, string roomId, string text)
    {
        var message = new ChatMessage(
            Guid.NewGuid().ToString(),
            DateTime.UtcNow,
            sender.UserId!,
            text,
            roomId
        );
        
        // A tutti nel gruppo/room
        await _chatNotifier.SendToGroupAsync(message, roomId);
    }
    
    public async Task SendPrivateMessage(ISession sender, string targetUserId, string text)
    {
        var message = new ChatMessage(
            Guid.NewGuid().ToString(),
            DateTime.UtcNow,
            sender.UserId!,
            text,
            "private"
        );
        
        // Solo al destinatario
        await _chatNotifier.SendToUserAsync(message, targetUserId);
    }
}
```

### Transport Implementation

```csharp
// SignalR implementation
public class SignalRTargetedNotifier<T> : ITargetedNotifier<T> where T : IMessage
{
    private readonly IHubContext<AppHub> _hub;
    
    public async Task BroadcastAsync(T message, CancellationToken ct)
    {
        await _hub.Clients.All.SendAsync(typeof(T).Name, message, ct);
    }
    
    public async Task SendToSessionAsync(T message, string sessionId, CancellationToken ct)
    {
        await _hub.Clients.Client(sessionId).SendAsync(typeof(T).Name, message, ct);
    }
    
    public async Task SendToUserAsync(T message, string userId, CancellationToken ct)
    {
        await _hub.Clients.User(userId).SendAsync(typeof(T).Name, message, ct);
    }
    
    public async Task SendToGroupAsync(T message, string groupId, CancellationToken ct)
    {
        await _hub.Clients.Group(groupId).SendAsync(typeof(T).Name, message, ct);
    }
    
    public async Task BroadcastExceptAsync(T message, ISession except, CancellationToken ct)
    {
        await _hub.Clients.AllExcept(except.SessionId).SendAsync(typeof(T).Name, message, ct);
    }
}

// InMemory per test
public class InMemoryTargetedNotifier<T> : ITargetedNotifier<T> where T : IMessage
{
    private readonly List<(string? Target, T Message)> _sent = new();
    
    public IReadOnlyList<(string? Target, T Message)> SentMessages => _sent;
    
    public Task SendToSessionAsync(T message, string sessionId, CancellationToken ct)
    {
        _sent.Add((sessionId, message));
        return Task.CompletedTask;
    }
    
    // ... altri metodi simili
}
```

### Pro e Contro

| Pro | Contro |
|-----|--------|
| Modella bene SignalR | BB deve conoscere ISession |
| Targeted messaging naturale | Più complesso di INotifier |
| Groups, Users, Connections | Solo per real-time scenarios |
| Testabile con mock | Stato connessione da gestire |

### Quando Usare

- Real-time UI updates (SignalR)
- Chat applications
- Collaborative editing
- Live dashboards
- Qualsiasi scenario con "connessioni attive"

---

## Proposta 4: Pattern Ibrido (Composizione)

### Concetto

Combina tutti i pattern, la Box sceglie cosa le serve.

### Gerarchia Interfacce

```
                    ┌─────────────────────────────────┐
                    │      Communication Abstractions  │
                    ├─────────────────────────────────┤
                    │                                 │
                    │  INotifier<T>      → fire&forget│
                    │  IRequester<Q,R>   → req-resp   │
                    │  ITargetedNotifier<T> → targeted│
                    │  IChannel<T>       → bidir      │
                    │                                 │
                    └───────────────┬─────────────────┘
                                    │
        ┌───────────────────────────┼───────────────────────────┐
        │                           │                           │
        ▼                           ▼                           ▼
   ┌─────────┐               ┌─────────────┐             ┌──────────┐
   │InMemory │               │   SignalR   │             │ RabbitMQ │
   │ (test)  │               │(real-time)  │             │ (queue)  │
   └─────────┘               └─────────────┘             └──────────┘
```

### Interfacce Complete

```csharp
// ============ BASE ============

public interface IMessage
{
    string MessageId { get; }
    DateTime Timestamp { get; }
}

public interface IRequest<TResponse> : IMessage { }

// ============ FIRE & FORGET ============

public interface INotifier<TMessage> where TMessage : IMessage
{
    Task NotifyAsync(TMessage message, CancellationToken ct = default);
}

// ============ REQUEST-RESPONSE ============

public interface IRequester<TRequest, TResponse> 
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> RequestAsync(TRequest request, CancellationToken ct = default);
    Task<TResponse> RequestAsync(TRequest request, TimeSpan timeout, CancellationToken ct = default);
}

public interface IRequestHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    Task<TResponse> Handle(TRequest request, CancellationToken ct);
}

// ============ SESSION/TARGETED ============

public interface ISession
{
    string SessionId { get; }
    string? UserId { get; }
    IReadOnlyDictionary<string, object> Items { get; }
    bool IsConnected { get; }
}

public interface ISessionManager
{
    ISession? GetSession(string sessionId);
    ISession? GetSessionByUser(string userId);
    IEnumerable<ISession> GetSessionsInGroup(string groupId);
    Task AddToGroupAsync(ISession session, string groupId);
    Task RemoveFromGroupAsync(ISession session, string groupId);
}

public interface ITargetedNotifier<TMessage> where TMessage : IMessage
{
    Task BroadcastAsync(TMessage message, CancellationToken ct = default);
    Task SendToSessionAsync(TMessage message, string sessionId, CancellationToken ct = default);
    Task SendToUserAsync(TMessage message, string userId, CancellationToken ct = default);
    Task SendToGroupAsync(TMessage message, string groupId, CancellationToken ct = default);
}

// ============ BIDIRECTIONAL CHANNEL ============

public interface IChannel<TIn, TOut>
{
    IAsyncEnumerable<TIn> ReceiveAsync(CancellationToken ct);
    Task SendAsync(TOut message, CancellationToken ct);
    Task CloseAsync();
}

// Symmetric channel (same type both directions)
public interface IChannel<T> : IChannel<T, T> { }

// ============ CORRELATION (per Proposta 1) ============

public interface ICorrelatedMessage : IMessage
{
    string? CorrelationId { get; }
    string? ReplyTo { get; }
}
```

### Esempio: Box che usa Multiple Patterns

```csharp
public class OrderBox
{
    // Fire-and-forget per eventi di dominio
    private readonly INotifier<OrderCreated> _orderCreatedNotifier;
    private readonly INotifier<OrderShipped> _orderShippedNotifier;
    
    // Request-response per query sincrone
    private readonly IRequester<GetStock, StockInfo> _stockRequester;
    private readonly IRequester<ValidatePayment, PaymentResult> _paymentRequester;
    
    // Targeted per notifiche real-time a utente
    private readonly ITargetedNotifier<OrderStatusUpdate> _statusNotifier;
    
    public OrderBox(
        INotifier<OrderCreated> orderCreatedNotifier,
        INotifier<OrderShipped> orderShippedNotifier,
        IRequester<GetStock, StockInfo> stockRequester,
        IRequester<ValidatePayment, PaymentResult> paymentRequester,
        ITargetedNotifier<OrderStatusUpdate> statusNotifier)
    {
        _orderCreatedNotifier = orderCreatedNotifier;
        _orderShippedNotifier = orderShippedNotifier;
        _stockRequester = stockRequester;
        _paymentRequester = paymentRequester;
        _statusNotifier = statusNotifier;
    }
    
    public async Task<Order> CreateOrder(string userId, List<OrderItem> items)
    {
        // 1. Request-Response: verifica stock
        foreach (var item in items)
        {
            var stock = await _stockRequester.RequestAsync(
                new GetStock(item.ProductId),
                timeout: TimeSpan.FromSeconds(5)
            );
            
            if (stock.Available < item.Quantity)
                throw new InsufficientStockException(item.ProductId);
        }
        
        // 2. Request-Response: valida pagamento
        var payment = await _paymentRequester.RequestAsync(
            new ValidatePayment(userId, items.Sum(i => i.Total))
        );
        
        if (!payment.IsValid)
            throw new PaymentException(payment.Error);
        
        // 3. Crea ordine
        var order = new Order(userId, items);
        
        // 4. Fire-and-forget: notifica sistema (altri servizi)
        await _orderCreatedNotifier.NotifyAsync(new OrderCreated(order.Id, userId));
        
        // 5. Targeted: notifica real-time a utente specifico
        await _statusNotifier.SendToUserAsync(
            new OrderStatusUpdate(order.Id, "Created", "Il tuo ordine è stato creato"),
            userId
        );
        
        return order;
    }
}
```

### DI Configuration

```csharp
public static class CommunicationServiceExtensions
{
    // Test environment
    public static IServiceCollection AddInMemoryCommunication(this IServiceCollection services)
    {
        services.AddSingleton(typeof(INotifier<>), typeof(InMemoryNotifier<>));
        services.AddSingleton(typeof(IRequester<,>), typeof(InMemoryRequester<,>));
        services.AddSingleton(typeof(ITargetedNotifier<>), typeof(InMemoryTargetedNotifier<>));
        return services;
    }
    
    // Production environment
    public static IServiceCollection AddProductionCommunication(this IServiceCollection services)
    {
        // Backend-to-backend: RabbitMQ
        services.AddSingleton(typeof(INotifier<>), typeof(RabbitMQNotifier<>));
        services.AddSingleton(typeof(IRequester<,>), typeof(RabbitMQRequester<,>));
        
        // Backend-to-frontend: SignalR
        services.AddSingleton(typeof(ITargetedNotifier<>), typeof(SignalRTargetedNotifier<>));
        
        return services;
    }
    
    // Mixed: some messages go different routes
    public static IServiceCollection AddMixedCommunication(this IServiceCollection services)
    {
        // Domain events → RabbitMQ
        services.AddSingleton<INotifier<OrderCreated>, RabbitMQNotifier<OrderCreated>>();
        services.AddSingleton<INotifier<OrderShipped>, RabbitMQNotifier<OrderShipped>>();
        
        // Queries → Direct (in-process)
        services.AddSingleton<IRequester<GetStock, StockInfo>, DirectRequester<GetStock, StockInfo>>();
        
        // UI updates → SignalR
        services.AddSingleton<ITargetedNotifier<OrderStatusUpdate>, SignalRTargetedNotifier<OrderStatusUpdate>>();
        
        return services;
    }
}
```

### Pro e Contro

| Pro | Contro |
|-----|--------|
| Massima flessibilità | Più interfacce da conoscere |
| Ogni BB prende solo ciò che serve | Configurazione DI più complessa |
| Pattern giusto per ogni scenario | Overhead cognitivo iniziale |
| Scalabile e testabile | Serve disciplina nel team |

### Quando Usare

- Sistemi complessi con requisiti misti
- Quando hai sia backend processing che real-time UI
- Progetti che cresceranno nel tempo
- Team che può gestire la complessità

---

## Comparison Matrix

| Aspetto | P1: Correlation | P2: IRequester | P3: ISession | P4: Ibrida |
|---------|-----------------|----------------|--------------|------------|
| Complessità | Media | Bassa | Media | Alta |
| Fire-and-forget | ✅ | ✅ | ✅ | ✅ |
| Request-Response | Via correlation | ✅ Nativo | ❌ | ✅ |
| Targeted | ❌ | ❌ | ✅ Nativo | ✅ |
| Bidirectional | ❌ | ❌ | Parziale | ✅ |
| Testabilità | ✅ | ✅ | ✅ | ✅ |
| Cross-technology | ✅ | ✅ | ✅ | ✅ |
| Learning curve | Media | Bassa | Media | Alta |

## Decision Tree

```
Che tipo di comunicazione serve?
│
├─► Solo fire-and-forget?
│   └─► INotifier base (già in BBC Pattern)
│
├─► Serve risposta sincrona?
│   ├─► Tra backend services?
│   │   └─► Proposta 2 (IRequester)
│   └─► Cross-technology?
│       └─► Proposta 1 (Correlation) o Proposta 2
│
├─► Real-time a client specifici?
│   └─► Proposta 3 (ISession + ITargetedNotifier)
│
├─► Chat/Streaming bidirezionale?
│   └─► Proposta 4 (IChannel)
│
└─► Mix di tutto?
    └─► Proposta 4 (Ibrida)
```

## Raccomandazione Incrementale

1. **Inizia con**: `INotifier<T>` (fire-and-forget)
2. **Aggiungi quando serve**: `IRequester<Q,R>` (request-response)
3. **Per SignalR/real-time**: `ITargetedNotifier<T>` + `ISession`
4. **Per streaming**: `IChannel<T>`

Non implementare tutto subito. Aggiungi pattern quando il requisito emerge.

## Note per Claude Code

Quando discuti questi pattern:

1. **Chiedi il caso d'uso**: "Che tipo di comunicazione serve tra queste Box?"
2. **Parti semplice**: Proponi INotifier prima di pattern complessi
3. **Valuta trade-offs**: Ogni pattern ha costi
4. **Mock first**: Qualsiasi pattern scelto deve essere mockabile
5. **Transport agnostico**: La Box non deve sapere se è SignalR o RabbitMQ
