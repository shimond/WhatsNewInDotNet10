namespace ServerSentEvents.Stock;

public record StockEvent(int ProductId, string Name, int Quantity);
