# DeliveryRoutes - Taller 5: Archivos Planos y Grafos

Programa en C# / .NET que calcula una ruta corta para recoger y entregar 30 paquetes en una ciudad modelada como grafo dirigido y ponderado.

## Cómo ejecutar

```bash
dotnet run -- city.txt packages.txt D
```

O sin argumentos (pide las rutas por consola).

Para el ejemplo pequeño:

```bash
dotnet run -- city_mini.txt packages_mini.txt A
```

## Estrategia

El problema es una variante del Pickup and Delivery Problem (PDP), NP-duro. Con 60 paradas no se pueden probar todas las combinaciones (60!/2^30 es enorme).

1. **Dijkstra** desde cada punto relevante (inicio + pickups + deliveries) para obtener distancias y caminos mínimos en el grafo dirigido.
2. **Heurística de inserción**: se insertan los paquetes uno a uno en el mejor par de posiciones (recogida antes que entrega).
3. **Mejoras locales**:
   - Reubicación de paquetes completos (sacar y reinsertar).
   - Movimiento de paradas individuales respetando precedencia.
4. Se ejecutan múltiples ensayos con órdenes aleatorios de paquetes (semilla fija 42) y se conserva la mejor ruta.

Esto produce rutas válidas de buena calidad en pocos segundos.

## Salida del ejemplo pequeño (sección 6)

```
Posición inicial: A
Paquetes: 3   Ubicaciones: 7   Calles: 13

 1. Ir de A a C (400 m): recoger paquete 1.
      Camino: A -> B -> C
 2. Ir de C a E (350 m): recoger paquete 2.
      Camino: C -> B -> E
 3. Ir de E a G (270 m): entregar paquete 1 y recoger paquete 3.
      Camino: E -> F -> G
 4. Ir de G a A (820 m): entregar paquete 3.
      Camino: G -> F -> E -> B -> A
 5. Ir de A a D (600 m): entregar paquete 2.
      Camino: A -> B -> C -> D

Todos los paquetes fueron recogidos y entregados.
Recorrido total: 2.44 km
```

(Nota: el orden de paradas puede variar respecto al del enunciado, pero el total es óptimo 2.44 km.)

## Salida con city.txt / packages.txt / D

Recorrido total obtenido: **31.27 km** (por debajo de 32 km).

La salida completa se genera al ejecutar el programa.
