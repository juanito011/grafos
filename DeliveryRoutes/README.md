# DeliveryRoutes — Taller 5: Archivos Planos y Grafos

Programa de consola en C# / .NET 8 que lee el mapa de una ciudad (grafo dirigido y ponderado) y la lista de
30 paquetes, y calcula una ruta corta para recogerlos y entregarlos todos.

## Cómo ejecutar

Los cuatro archivos `.txt` están en la carpeta del proyecto (junto a `DeliveryRoutes.csproj`), así que desde esa carpeta:

```bash
dotnet run -- city.txt packages.txt D
dotnet run -- city_mini.txt packages_mini.txt A     # ejemplo pequeño: debe dar 2.44 km
```

Sin argumentos, el programa pide por consola las rutas de los dos archivos y la posición inicial.
Los `.txt` también se copian junto al ejecutable (`bin/Debug/net8.0`), y si una ruta relativa no se encuentra en la
carpeta actual el programa la busca allí.

## Estructura

```
DeliveryRoutes/
|-- Program.cs                 lee argumentos / consola, llama al backend, imprime
|-- Backend/
|   |-- Edge.cs, Graph.cs      grafo con lista de adyacencia
|   |-- CityMap.cs             grafo + conteo de calles leídas
|   |-- CityFile.cs            carga y valida city.txt (TwoWay = 2 aristas, OneWay = 1)
|   |-- ShortestPaths.cs       Dijkstra con PriorityQueue y reconstrucción del camino
|   |-- Package.cs, Stop.cs    Package(Id, Pickup, Delivery) y Stop(Location, Kind, PackageId)
|   |-- PackageFile.cs         carga packages.txt, valida y agrupa por paquete
|   |-- RoutePlanner.cs        validación de alcanzabilidad + heurística de ruta
|   |-- RoutePrinter.cs        salida paso a paso
|   `-- DeterministicRandom.cs generador con semilla fija (resultado reproducible)
```

## Validaciones

Antes de calcular nada se valida, con mensaje claro y número de línea cuando aplica: formato de cada línea,
distancia positiva, sentido `TwoWay`/`OneWay`, calles repetidas (`A,B` y `B,A` son la misma), ubicaciones que no
existen (en los paquetes y en la posición inicial), acción `Pickup`/`Delivery`, número de paquete entero mayor que 0,
recogidas o entregas repetidas o faltantes, y que desde la posición inicial y desde cada punto de recogida/entrega se
pueda llegar a todos los demás respetando las calles de un solo sentido.

## Estrategia

**1. Distancias exactas (Dijkstra).** Se ejecuta Dijkstra desde la posición inicial y desde cada punto de recogida o
entrega (a lo sumo 61) y se guarda la tabla de distancias mínimas y los predecesores para reconstruir cada camino.
Como el grafo es dirigido, la distancia de X a Y puede ser distinta de la de Y a X. BFS no sirve porque minimiza el
número de calles, no los metros.

**2. Orden de las paradas (heurística).** Con 30 paquetes hay 60 paradas y 60!/2^30 órdenes válidos (un número de
73 cifras): es imposible probarlos todos. Este problema es una variante del TSP (Pickup and Delivery Problem), así que
se usa una heurística que no garantiza el óptimo pero da muy buenas rutas en pocos segundos:

1. **Inserción más barata:** la ruta se construye paquete por paquete; de cada uno se prueban todas las posiciones
   para su recogida y su entrega (la recogida antes que la entrega) y se elige la que menos alarga la ruta.
2. **Reubicación de paquetes:** se saca un paquete completo y se vuelve a insertar en su mejor posición, mientras la
   ruta siga mejorando.
3. **Reinicios:** como el resultado depende del orden en que se insertan los paquetes, se repite con 100 órdenes
   aleatorios (semilla fija) y se conserva la mejor ruta.
4. **Búsqueda por vecindario grande:** sobre la mejor ruta se quitan 2 a 6 paquetes al azar y se reinsertan de la mejor
   forma; se aceptan rutas algo peores al principio (como en el recocido simulado) para no quedarse atascado en un
   óptimo local, y se conserva siempre la mejor ruta encontrada.

Cada costo de inserción se calcula con la tabla de distancias en lugar de recalcular toda la ruta, y por eso el
programa termina en pocos segundos. Al final se verifica con `IsValid` (cada paquete recogido una vez y entregado una
vez, después de recogerlo, en su punto) y que el total impreso sea igual a la suma de los tramos.

## Salida con city.txt / packages.txt / D

```
(ejecutar `dotnet run -- city.txt packages.txt D > salida.txt` y pegar aquí el contenido completo)
```

## Salida del ejemplo pequeño

```
(ejecutar `dotnet run -- city_mini.txt packages_mini.txt A` y pegar aquí la salida; el total debe ser 2.44 km)
```
