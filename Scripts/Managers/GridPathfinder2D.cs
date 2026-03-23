using Godot;
using System.Collections.Generic;

public static class GridPathfinder2D
{
	private static readonly Vector2I[] NeighborOffsets =
	{
		new Vector2I(1, 0),
		new Vector2I(-1, 0),
		new Vector2I(0, 1),
		new Vector2I(0, -1)
	};

	public static List<Vector2> FindPath(
		Node2D seeker,
		Vector2 startWorld,
		Vector2 goalWorld,
		float cellSize,
		int searchPaddingCells)
	{
		if (seeker == null || seeker.GetWorld2D() == null || cellSize <= 0f)
			return new List<Vector2> { goalWorld };

		Vector2I startCell = WorldToCell(startWorld, cellSize);
		Vector2I goalCell = WorldToCell(goalWorld, cellSize);
		Rect2I searchBounds = BuildSearchBounds(startCell, goalCell, searchPaddingCells);

		var space = seeker.GetWorld2D().DirectSpaceState;
		var walkableCache = new Dictionary<Vector2I, bool>();

		startCell = FindNearestWalkableCell(startCell, searchBounds, seeker, space, cellSize, walkableCache);
		goalCell = FindNearestWalkableCell(goalCell, searchBounds, seeker, space, cellSize, walkableCache);

		var openSet = new PriorityQueue<Vector2I, int>();
		var cameFrom = new Dictionary<Vector2I, Vector2I>();
		var gScore = new Dictionary<Vector2I, int>();
		var closed = new HashSet<Vector2I>();

		gScore[startCell] = 0;
		openSet.Enqueue(startCell, Heuristic(startCell, goalCell));

		while (openSet.Count > 0)
		{
			Vector2I current = openSet.Dequeue();
			if (closed.Contains(current))
				continue;

			if (current == goalCell)
				return ReconstructPath(cameFrom, current, goalWorld, cellSize);

			closed.Add(current);
			int currentCost = gScore[current];

			foreach (Vector2I offset in NeighborOffsets)
			{
				Vector2I neighbor = current + offset;
				if (!searchBounds.HasPoint(neighbor))
					continue;

				if (!IsCellWalkable(neighbor, seeker, space, cellSize, walkableCache))
					continue;

				int tentativeCost = currentCost + 1;
				if (gScore.TryGetValue(neighbor, out int existingCost) && tentativeCost >= existingCost)
					continue;

				cameFrom[neighbor] = current;
				gScore[neighbor] = tentativeCost;
				openSet.Enqueue(neighbor, tentativeCost + Heuristic(neighbor, goalCell));
			}
		}

		return new List<Vector2> { goalWorld };
	}

	private static Vector2I WorldToCell(Vector2 point, float cellSize)
	{
		return new Vector2I(
			Mathf.RoundToInt(point.X / cellSize),
			Mathf.RoundToInt(point.Y / cellSize)
		);
	}

	private static Vector2 CellToWorld(Vector2I cell, float cellSize)
	{
		return new Vector2(cell.X * cellSize, cell.Y * cellSize);
	}

	private static Rect2I BuildSearchBounds(Vector2I a, Vector2I b, int padding)
	{
		int minX = Mathf.Min(a.X, b.X) - padding;
		int minY = Mathf.Min(a.Y, b.Y) - padding;
		int maxX = Mathf.Max(a.X, b.X) + padding;
		int maxY = Mathf.Max(a.Y, b.Y) + padding;
		return new Rect2I(new Vector2I(minX, minY), new Vector2I(maxX - minX + 1, maxY - minY + 1));
	}

	private static int Heuristic(Vector2I a, Vector2I b)
	{
		return Mathf.Abs(a.X - b.X) + Mathf.Abs(a.Y - b.Y);
	}

	private static Vector2I FindNearestWalkableCell(
		Vector2I origin,
		Rect2I bounds,
		Node2D seeker,
		PhysicsDirectSpaceState2D space,
		float cellSize,
		Dictionary<Vector2I, bool> walkableCache)
	{
		if (IsCellWalkable(origin, seeker, space, cellSize, walkableCache))
			return origin;

		int maxRadius = 8;
		for (int radius = 1; radius <= maxRadius; radius++)
		{
			for (int y = -radius; y <= radius; y++)
			{
				for (int x = -radius; x <= radius; x++)
				{
					if (Mathf.Abs(x) != radius && Mathf.Abs(y) != radius)
						continue;

					Vector2I candidate = origin + new Vector2I(x, y);
					if (!bounds.HasPoint(candidate))
						continue;

					if (IsCellWalkable(candidate, seeker, space, cellSize, walkableCache))
						return candidate;
				}
			}
		}

		return origin;
	}

	private static bool IsCellWalkable(
		Vector2I cell,
		Node2D seeker,
		PhysicsDirectSpaceState2D space,
		float cellSize,
		Dictionary<Vector2I, bool> walkableCache)
	{
		if (walkableCache.TryGetValue(cell, out bool isWalkable))
			return isWalkable;

		Vector2 worldPoint = CellToWorld(cell, cellSize);
		var query = new PhysicsPointQueryParameters2D
		{
			Position = worldPoint,
			CollideWithBodies = true,
			CollideWithAreas = false
		};

		var hits = space.IntersectPoint(query);
		bool blocked = false;

		foreach (var hit in hits)
		{
			if (!hit.TryGetValue("collider", out Variant colliderVar))
				continue;

			GodotObject collider = colliderVar.AsGodotObject();
			if (collider == seeker)
				continue;

			if (collider is StaticBody2D)
			{
				blocked = true;
				break;
			}
		}

		isWalkable = !blocked;
		walkableCache[cell] = isWalkable;
		return isWalkable;
	}

	private static List<Vector2> ReconstructPath(
		Dictionary<Vector2I, Vector2I> cameFrom,
		Vector2I goal,
		Vector2 goalWorld,
		float cellSize)
	{
		var cellPath = new List<Vector2I> { goal };
		Vector2I current = goal;

		while (cameFrom.TryGetValue(current, out Vector2I previous))
		{
			current = previous;
			cellPath.Add(current);
		}

		cellPath.Reverse();

		var worldPath = new List<Vector2>(cellPath.Count + 1);
		for (int i = 0; i < cellPath.Count; i++)
		{
			worldPath.Add(CellToWorld(cellPath[i], cellSize));
		}

		worldPath.Add(goalWorld);
		return worldPath;
	}
}
