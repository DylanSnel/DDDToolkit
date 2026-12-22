using DTS.DDD.Abstractions.Attributes;

[assembly: Module("Ordering")]

// The endpoint below names ShippingContext and Shipment, which Shipping does not publish. Without this line DDD00022
// reports both, and the build fails on WarningsAsErrors.
[assembly: ModuleBridge("Shipping")]
