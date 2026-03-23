using Godot;
using System.Collections.Generic;

public partial class Main : Node2D
{
	private const string UnitScenePath = "res://Scenes/Units/Unit.tscn";
	private const float SpawnPadding = 24f;

	[Export] public bool AutoSpawnEnabled = false;
	[Export(PropertyHint.Range, "0,100,1")] public int SpawnsPerSecondPerTeam = 10;

	private readonly List<Unit> _selectedUnits = new();
	private readonly RandomNumberGenerator _rng = new();

	private bool _isDragging = false;
	private Vector2 _dragStartScreen;
	private Vector2 _dragCurrentScreen;
	private Vector2 _dragStartWorld;
	private Vector2 _dragCurrentWorld;

	private ColorRect _selectionBox;
	private Label _resourceLabel;
	private Node _unitsNode;
	private Polygon2D _ground;
	private GameEconomy _economy;
	private PackedScene _unitScene;
	private Rect2 _worldBounds = new Rect2(0f, 0f, 3000f, 2000f);
	private int _spawnCounter = 0;
	private double _playerSpawnAccumulator = 0.0;
	private double _enemySpawnAccumulator = 0.0;

	public override void _Ready()
	{
		_selectionBox = GetNode<ColorRect>("UI/SelectionBox");
		_resourceLabel = GetNodeOrNull<Label>("UI/ResourceLabel");
		_unitsNode = GetNode("Units");
		_ground = GetNodeOrNull<Polygon2D>("Map/Ground");
		_economy = GetNodeOrNull<GameEconomy>("Economy");
		_unitScene = GD.Load<PackedScene>(UnitScenePath);
		_rng.Randomize();

		_selectionBox.Visible = false;
		UpdateWorldBoundsFromGround();
		_economy?.BindLabel(_resourceLabel);

		GD.Print("Main ready");
	}

	public override void _UnhandledInput(InputEvent @event)
	{
		if (TryHandleSpawnHotkeys(@event))
			return;

		if (@event is InputEventMouseButton mouseButton)
		{
			if (mouseButton.ButtonIndex == MouseButton.Left)
			{
				if (mouseButton.Pressed)
				{
					BeginSelection(mouseButton.Position);
				}
				else
				{
					EndSelection(mouseButton.Position);
				}
			}
			else if (mouseButton.ButtonIndex == MouseButton.Right && mouseButton.Pressed)
			{
				HandleRightClick();
			}
		}
		else if (@event is InputEventMouseMotion mouseMotion)
		{
			if (_isDragging)
			{
				UpdateSelectionDrag(mouseMotion.Position);
			}
		}
	}

	public override void _Process(double delta)
	{
		if (AutoSpawnEnabled && SpawnsPerSecondPerTeam > 0)
		{
			_playerSpawnAccumulator += SpawnsPerSecondPerTeam * delta;
			_enemySpawnAccumulator += SpawnsPerSecondPerTeam * delta;
		}

		while (_playerSpawnAccumulator >= 1.0)
		{
			SpawnUnit(Unit.TeamType.Player);
			_playerSpawnAccumulator -= 1.0;
		}

		while (_enemySpawnAccumulator >= 1.0)
		{
			SpawnUnit(Unit.TeamType.Enemy);
			_enemySpawnAccumulator -= 1.0;
		}
	}

	private bool TryHandleSpawnHotkeys(InputEvent @event)
	{
		if (@event is not InputEventKey keyEvent)
			return false;

		if (!keyEvent.Pressed || keyEvent.Echo)
			return false;

		if (keyEvent.Keycode == Key.Key1 || keyEvent.Keycode == Key.Kp1)
		{
			SpawnUnit(Unit.TeamType.Player);
			return true;
		}

		if (keyEvent.Keycode == Key.Key2 || keyEvent.Keycode == Key.Kp2)
		{
			SpawnUnit(Unit.TeamType.Enemy);
			return true;
		}

		if (keyEvent.Keycode == Key.Q)
		{
			return QueueWorkerFromNearestTownHall();
		}

		if (keyEvent.Keycode == Key.W)
		{
			return QueueSpearmanFromNearestBarracks();
		}

		return false;
	}

	private bool QueueWorkerFromNearestTownHall()
	{
		TownHall townHall = FindNearestNodeInGroup<TownHall>("player_town_halls", GetGlobalMousePosition());
		if (townHall == null)
			return false;

		bool queued = townHall.QueueWorker();
		GD.Print(queued ? "Queued worker" : "Failed to queue worker (resources/population)");
		return queued;
	}

	private bool QueueSpearmanFromNearestBarracks()
	{
		Barracks barracks = FindNearestNodeInGroup<Barracks>("player_barracks", GetGlobalMousePosition());
		if (barracks == null)
			return false;

		bool queued = barracks.QueueSpearman();
		GD.Print(queued ? "Queued spearman" : "Failed to queue spearman (resources/population)");
		return queued;
	}

	private T FindNearestNodeInGroup<T>(string groupName, Vector2 aroundPoint) where T : Node2D
	{
		var nodes = GetTree().GetNodesInGroup(groupName);
		T nearest = null;
		float nearestDist = float.MaxValue;

		foreach (Node node in nodes)
		{
			if (node is not T typed)
				continue;

			float dist = typed.GlobalPosition.DistanceTo(aroundPoint);
			if (dist < nearestDist)
			{
				nearestDist = dist;
				nearest = typed;
			}
		}

		return nearest;
	}

	private void SpawnUnit(Unit.TeamType team)
	{
		if (_unitScene == null)
		{
			GD.PushWarning($"Unit scene not found at {UnitScenePath}");
			return;
		}

		Node instance = _unitScene.Instantiate();
		if (instance is not Unit unit)
		{
			GD.PushWarning($"Scene {UnitScenePath} did not instantiate as Unit");
			instance.QueueFree();
			return;
		}

		unit.Team = team;
		unit.GlobalPosition = GetRandomSpawnPosition();
		unit.Name = $"{team}Spawn{++_spawnCounter}";
		_unitsNode.AddChild(unit);

		GD.Print("Spawned ", team, " at ", unit.GlobalPosition);
	}

	private Vector2 GetRandomSpawnPosition()
	{
		float minX = _worldBounds.Position.X + SpawnPadding;
		float minY = _worldBounds.Position.Y + SpawnPadding;
		float maxX = _worldBounds.End.X - SpawnPadding;
		float maxY = _worldBounds.End.Y - SpawnPadding;

		if (minX > maxX || minY > maxY)
			return _worldBounds.GetCenter();

		return new Vector2(
			_rng.RandfRange(minX, maxX),
			_rng.RandfRange(minY, maxY)
		);
	}

	private void UpdateWorldBoundsFromGround()
	{
		if (_ground == null || _ground.Polygon.Length == 0)
			return;

		Vector2 firstWorldPoint = _ground.ToGlobal(_ground.Polygon[0]);
		float minX = firstWorldPoint.X;
		float minY = firstWorldPoint.Y;
		float maxX = firstWorldPoint.X;
		float maxY = firstWorldPoint.Y;

		for (int i = 1; i < _ground.Polygon.Length; i++)
		{
			Vector2 worldPoint = _ground.ToGlobal(_ground.Polygon[i]);
			minX = Mathf.Min(minX, worldPoint.X);
			minY = Mathf.Min(minY, worldPoint.Y);
			maxX = Mathf.Max(maxX, worldPoint.X);
			maxY = Mathf.Max(maxY, worldPoint.Y);
		}

		_worldBounds = new Rect2(
			new Vector2(minX, minY),
			new Vector2(maxX - minX, maxY - minY)
		);
	}

	private void BeginSelection(Vector2 screenPosition)
	{
		_isDragging = true;

		_dragStartScreen = screenPosition;
		_dragCurrentScreen = screenPosition;

		_dragStartWorld = GetGlobalMousePosition();
		_dragCurrentWorld = _dragStartWorld;

		_selectionBox.Visible = true;
		UpdateSelectionBoxVisual();

		GD.Print("Begin drag screen=", _dragStartScreen, " world=", _dragStartWorld);
	}

	private void UpdateSelectionDrag(Vector2 screenPosition)
	{
		_dragCurrentScreen = screenPosition;
		_dragCurrentWorld = GetGlobalMousePosition();

		UpdateSelectionBoxVisual();
	}

	private void EndSelection(Vector2 screenPosition)
	{
		if (!_isDragging)
			return;

		_isDragging = false;

		_dragCurrentScreen = screenPosition;
		_dragCurrentWorld = GetGlobalMousePosition();

		Rect2 screenRect = MakeRect(_dragStartScreen, _dragCurrentScreen);
		Rect2 worldRect = MakeRect(_dragStartWorld, _dragCurrentWorld);

		_selectionBox.Visible = false;

		GD.Print("End drag screenRect=", screenRect, " worldRect=", worldRect);

		if (screenRect.Size.Length() < 10f)
		{
			HandleSingleClickSelection();
		}
		else
		{
			HandleDragBoxSelection(worldRect);
		}
	}

	private void HandleSingleClickSelection()
	{
		ClearSelection();

		Vector2 worldPos = GetGlobalMousePosition();
		var space = GetWorld2D().DirectSpaceState;

		var query = new PhysicsPointQueryParameters2D
		{
			Position = worldPos,
			CollideWithBodies = true
		};

		var results = space.IntersectPoint(query);

		GD.Print("Single click at ", worldPos, " results=", results.Count);

		foreach (var result in results)
		{
			if (result.TryGetValue("collider", out Variant colliderVar))
			{
				GodotObject collider = colliderVar.AsGodotObject();

				if (collider is Unit unit)
				{
					GD.Print("Clicked unit ", unit.Name, " team=", unit.Team);

					if (unit.Team == Unit.TeamType.Player)
					{
						_selectedUnits.Add(unit);
						unit.SetSelected(true);
					}

					break;
				}
			}
		}

		GD.Print("Selected count=", _selectedUnits.Count);
	}

	private void HandleDragBoxSelection(Rect2 worldRect)
	{
		ClearSelection();

		int found = 0;

		foreach (Node child in _unitsNode.GetChildren())
		{
			if (child is Unit unit)
			{
				GD.Print("Check unit ", unit.Name, " pos=", unit.GlobalPosition, " team=", unit.Team);

				if (unit.Team == Unit.TeamType.Player && worldRect.HasPoint(unit.GlobalPosition))
				{
					_selectedUnits.Add(unit);
					unit.SetSelected(true);
					found++;
				}
			}
		}

		GD.Print("Drag selected count=", found);
	}

	private void HandleRightClick()
	{
		Vector2 worldPos = GetGlobalMousePosition();
		var space = GetWorld2D().DirectSpaceState;

		var query = new PhysicsPointQueryParameters2D
		{
			Position = worldPos,
			CollideWithBodies = true
		};

		var results = space.IntersectPoint(query);

		Unit clickedUnit = null;

		foreach (var result in results)
		{
			if (result.TryGetValue("collider", out Variant colliderVar))
			{
				GodotObject collider = colliderVar.AsGodotObject();
				if (collider is Unit unit)
				{
					clickedUnit = unit;
					break;
				}
			}
		}

		if (clickedUnit != null && _selectedUnits.Count > 0)
		{
			bool isEnemy = false;

			foreach (var selected in _selectedUnits)
			{
				if (selected.IsEnemyTo(clickedUnit))
				{
					isEnemy = true;
					break;
				}
			}

			if (isEnemy)
			{
				foreach (var selected in _selectedUnits)
				{
					if (selected.IsEnemyTo(clickedUnit))
						selected.Attack(clickedUnit);
				}

				GD.Print("Attack command on ", clickedUnit.Name);
				return;
			}
		}

		float spacing = 40f;
		int columns = Mathf.CeilToInt(Mathf.Sqrt(_selectedUnits.Count));

		for (int i = 0; i < _selectedUnits.Count; i++)
		{
			int row = i / columns;
			int col = i % columns;

			Vector2 offset = new Vector2(
				(col - (columns - 1) / 2.0f) * spacing,
				row * spacing
			);

			_selectedUnits[i].MoveTo(worldPos + offset);
		}

		GD.Print("Move command count=", _selectedUnits.Count, " target=", worldPos);
	}

	private void ClearSelection()
	{
		foreach (Unit unit in _selectedUnits)
		{
			unit.SetSelected(false);
		}

		_selectedUnits.Clear();
	}

	private void UpdateSelectionBoxVisual()
	{
		Rect2 rect = MakeRect(_dragStartScreen, _dragCurrentScreen);
		_selectionBox.Position = rect.Position;
		_selectionBox.Size = rect.Size;
	}

	private Rect2 MakeRect(Vector2 a, Vector2 b)
	{
		Vector2 topLeft = new Vector2(
			Mathf.Min(a.X, b.X),
			Mathf.Min(a.Y, b.Y)
		);

		Vector2 bottomRight = new Vector2(
			Mathf.Max(a.X, b.X),
			Mathf.Max(a.Y, b.Y)
		);

		return new Rect2(topLeft, bottomRight - topLeft);
	}
	
}
