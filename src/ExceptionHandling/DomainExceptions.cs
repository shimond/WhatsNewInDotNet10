namespace ExceptionHandlingDemo;

public sealed class ProductNotFoundException(int productId)
    : Exception($"Product {productId} does not exist");

public sealed class OutOfStockException(int productId, int requested, int left)
    : Exception($"Product {productId}: requested {requested}, only {left} left");
