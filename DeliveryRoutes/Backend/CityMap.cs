namespace Backend;

/// <summary>The directed graph of the city plus counters of the streets read from the file.</summary>
public record CityMap(Graph<string> Graph, int StreetCount, int OneWayCount);
