# AI & Traffic Module (Planned — Step 8)

Status: **NOT STARTED**

Planned components for Step 8 (after vertical slice Play Mode verification in Unity):
- `PedestrianNpcController.cs`: NavMesh/waypoint sidewalk walkers with obstacle avoidance, idle stops, and player reaction.
- `TrafficVehicleAI.cs`: Lane-following vehicles with forward raycast spacing, intersection yield/signal logic, and distance-based pooling via `BharatOpenWorld.Optimization.SimpleObjectPool`.
- `TrafficSpawner.cs`: Distance-ring spawn/despawn manager calibrated for TECNO Camon 20 Pro CPU/RAM budgets.
