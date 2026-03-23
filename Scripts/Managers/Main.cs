using Godot;
using System.Collections.Generic;

public partial class Main : Node2D
{
	private readonly List<Unit> _selectedUnits = new();

	private bool _isDragging = false;
	private Vector2 _dragStartScreen;
	private Vector2 _dragCurrentScreen;
	private Vector2 _dragStartWorld;
	private Vector2 _dragCurrentWorld;

	private ColorRect _selectionBox;
	private Node _unitsNode;

	public override void _Ready()
	{
		_selectionBox = GetNode<ColorRect>("UI/SelectionBox");
		_unitsNode = GetNode("Units");

		_selectionBox.Visible = false;

		GD.Print("Main ready");
	}

	public override void _UnhandledInput(InputEvent @event)
	{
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
