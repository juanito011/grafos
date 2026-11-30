namespace Backend;

public readonly record struct Package(int Id, string Pickup, string Delivery);

public enum StopKind { Pickup, Delivery }

public readonly record struct Stop(string Location, StopKind Kind, int PackageId);