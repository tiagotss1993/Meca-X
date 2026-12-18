using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

/// <summary>Implemente em objetos que criam "filhos" que o spawner deve passar a acompanhar (signal spawned_child).</summary>
public interface IX8SpawnsChildren { event Action<GameObject, bool> SpawnedChild; }
