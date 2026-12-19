using DTS.DDD.Abstractions.Attributes;

// A test project gets no module declaration from DDD_Module, so the error records of this project take their prefix
// from here: [ErrorCode("Stock.OutOfStock")] has the code Tests.Stock.OutOfStock.
[assembly: ErrorCodePrefix("Tests")]
