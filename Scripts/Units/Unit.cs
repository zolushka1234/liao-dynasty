using Godot;
using System.Collections.Generic;

public partial class Unit : CharacterBody2D
{
	public enum TeamType
	{
		Player,
		Enemy
	}

	public enum UnitClass
	{
		Worker,
		Spearman
	}

	[Export] public TeamType Team = TeamType.Player;
	[Export] public UnitClass ClassType = UnitClass.Spearman;
	[Export] public float MoveSpeed = 150f;
	[Export] public int MaxHp = 100;
	[Export] public int Damage = 10;
	[Export] public float AttackRange = 45f;
	[Export] public float AttackCooldown = 0.6f;
	[Export] public float DetectionRange = 3000f;
	[Export] public float GatherRange = 46f;
	[Export] public float GatherInterval = 1.2f;
	[Export] public int GatherAmount = 12;
	[Export] public float PathCellSize = 32f;
	[Export] public int PathSearchPaddingCells = 24;
	[Export] public float PathRecalculateInterval = 0.4f;

	private int _hp;
	private Vector2 _targetPosition;
	private bool _isMoving = false;
	private bool _isSelected = false;

	private Unit _attackTarget;
	private double _attackTimer = 0.0;
	private double _gatherTimer = 0.0;
	private double _pathRecalcTimer = 0.0;
	private Vector2 _pathDestination;
	private readonly List<Vector2> _currentPath = new();
	private int _pathIndex = 0;
	private ResourceNode _resourceTarget;
	private bool _populationRegistered = false;

	private Polygon2D _body;
	private Polygon2D _selectionRing;
	private ProgressBar _hpBar;
	private Label _hpLabel;
	private Label _unitLabel;

	public override void _Ready()
	{
		_hp = MaxHp;
		_targetPosition = GlobalPosition;

		_body = GetNodeOrNull<Polygon2D>("Polygon2D");
		_selectionRing = GetNodeOrNull<Polygon2D>("SelectionRing");
		_hpBar = GetNodeOrNull<ProgressBar>("HpBar");
		_hpLabel = GetNodeOrNull<Label>("HpLabel");
		_unitLabel = GetNodeOrNull<Label>("Label");

		ApplyClassStats();

		UpdateSelectionVisual();
		UpdateTeamColor();
		UpdateHpUI();
		UpdateUnitLabel();

		AddToGroup("units");

		if (Team == TeamType.Player)
			AddToGroup("player_units");
		else
			AddToGroup("enemy_units");

		if (Team == TeamType.Player && GameEconomy.Instance != null)
		{
			GameEconomy.Instance.AddPopulationUsed(1);
			_populationRegistered = true;
		}
	}

	public override void _PhysicsProcess(double delta)
	{
		_attackTimer -= delta;
		_gatherTimer -= delta;
		_pathRecalcTimer -= delta;
		bool isWorker = Team == TeamType.Player && ClassType == UnitClass.Worker;

		if (!isWorker && (_attackTarget == null || !IsInstanceValid(_attackTarget) || _attackTarget.IsDead()))
		{
			_attackTarget = FindNearestEnemyTarget();
		}

		if (_attackTarget != null && IsInstanceValid(_attackTarget) && !_attackTarget.IsDead())
		{
			float dist = GlobalPosition.DistanceTo(_attackTarget.GlobalPosition);

			if (dist <= AttackRange)
			{
				Velocity = Vector2.Zero;

				if (_attackTimer <= 0)
				{
					_attackTarget.TakeDamage(Damage);
					_attackTimer = AttackCooldown;
				}
			}
			else
			{
				MoveTowardsPosition(_attackTarget.GlobalPosition, false);
			}

			MoveAndSlide();
			return;
		}

		if (isWorker && !_isMoving && (_attackTarget == null || !IsInstanceValid(_attackTarget) || _attackTarget.IsDead()))
		{
			if (TryGatherResource())
			{
				MoveAndSlide();
				return;
			}
		}

		if (_isMoving)
		{
			MoveTowardsPosition(_targetPosition, true);
		}
		else
		{
			Velocity = Vector2.Zero;
		}

		MoveAndSlide();
	}

	public void MoveTo(Vector2 position)
	{
		if (Team != TeamType.Player)
			return;

		_targetPosition = position;
		_isMoving = true;
		_attackTarget = null;
		_resourceTarget = null;
		ClearPath();
	}

	public void SetSelected(bool selected)
	{
		if (Team != TeamType.Player)
			return;

		_isSelected = selected;
		UpdateSelectionVisual();
	}

	private void UpdateSelectionVisual()
	{
		if (_selectionRing != null)
			_selectionRing.Visible = _isSelected;
	}

	private void UpdateTeamColor()
	{
		if (_body == null)
			return;

		if (Team == TeamType.Player)
			_body.Color = new Color(0.3f, 0.8f, 1f);
		else
			_body.Color = new Color(1f, 0f, 0f);
	}

	private void UpdateHpUI()
	{
		if (_hpBar != null)
		{
			_hpBar.MaxValue = MaxHp;
			_hpBar.Value = _hp;

			float ratio = (float)_hp / MaxHp;
			if (ratio > 0.6f)
				_hpBar.Modulate = new Color(0f, 1f, 0f);
			else if (ratio > 0.3f)
				_hpBar.Modulate = new Color(1f, 1f, 0f);
			else
				_hpBar.Modulate = new Color(1f, 0f, 0f);
		}

		if (_hpLabel != null)
			_hpLabel.Text = $"{_hp}/{MaxHp}";
	}

	public bool IsEnemyTo(Unit other)
	{
		if (other == null)
			return false;

		return Team != other.Team;
	}

	public void Attack(Unit target)
	{
		if (target == null)
			return;

		if (!IsEnemyTo(target))
			return;

		_attackTarget = target;
		_isMoving = false;
		_resourceTarget = null;
		ClearPath();
	}

	private bool TryGatherResource()
	{
		if (_resourceTarget == null || !IsInstanceValid(_resourceTarget) || _resourceTarget.IsDepleted())
			_resourceTarget = FindNearestResourceTarget();

		if (_resourceTarget == null)
			return false;

		float dist = GlobalPosition.DistanceTo(_resourceTarget.GlobalPosition);
		if (dist > GatherRange)
		{
			MoveTowardsPosition(_resourceTarget.GlobalPosition, false);
			return true;
		}

		Velocity = Vector2.Zero;
		if (_gatherTimer > 0.0)
			return true;

		int harvested = _resourceTarget.Harvest(GatherAmount);
		if (harvested > 0 && GameEconomy.Instance != null)
		{
			if (_resourceTarget.Type == ResourceNode.ResourceType.Gold)
				GameEconomy.Instance.AddGold(harvested);
			else
				GameEconomy.Instance.AddLumber(harvested);
		}

		_gatherTimer = GatherInterval;
		return true;
	}

	private void MoveTowardsPosition(Vector2 destination, bool stopWhenReached)
	{
		EnsurePath(destination);

		Vector2 waypoint = GetActiveWaypoint(destination);
		Vector2 toWaypoint = waypoint - GlobalPosition;
		float waypointDistance = toWaypoint.Length();

		if (waypointDistance > 2f)
		{
			Velocity = toWaypoint.Normalized() * MoveSpeed;
		}
		else
		{
			Velocity = Vector2.Zero;
		}

		if (stopWhenReached && GlobalPosition.DistanceTo(destination) <= 8f)
		{
			Velocity = Vector2.Zero;
			_isMoving = false;
			ClearPath();
		}
	}

	private void EnsurePath(Vector2 destination)
	{
		bool destinationChanged = destination.DistanceTo(_pathDestination) > PathCellSize * 0.5f;
		bool needsRepath = _currentPath.Count == 0 || _pathIndex >= _currentPath.Count || _pathRecalcTimer <= 0.0 || destinationChanged;

		if (!needsRepath)
			return;

		_currentPath.Clear();
		_currentPath.AddRange(GridPathfinder2D.FindPath(this, GlobalPosition, destination, PathCellSize, PathSearchPaddingCells));
		_pathIndex = 0;
		_pathDestination = destination;
		_pathRecalcTimer = PathRecalculateInterval;
	}

	private Vector2 GetActiveWaypoint(Vector2 fallbackDestination)
	{
		while (_pathIndex < _currentPath.Count && GlobalPosition.DistanceTo(_currentPath[_pathIndex]) <= 8f)
		{
			_pathIndex++;
		}

		if (_pathIndex < _currentPath.Count)
			return _currentPath[_pathIndex];

		return fallbackDestination;
	}

	private void ClearPath()
	{
		_currentPath.Clear();
		_pathIndex = 0;
		_pathRecalcTimer = 0.0;
		_pathDestination = GlobalPosition;
	}

	private Unit FindNearestEnemyTarget()
	{
		string targetGroup = Team == TeamType.Player ? "enemy_units" : "player_units";
		var nodes = GetTree().GetNodesInGroup(targetGroup);

		Unit nearest = null;
		float nearestDist = DetectionRange;

		foreach (Node node in nodes)
		{
			if (node is Unit unit && !unit.IsDead())
			{
				float dist = GlobalPosition.DistanceTo(unit.GlobalPosition);
				if (dist < nearestDist)
				{
					nearestDist = dist;
					nearest = unit;
				}
			}
		}

		return nearest;
	}

	private ResourceNode FindNearestResourceTarget()
	{
		var nodes = GetTree().GetNodesInGroup("resource_nodes");
		ResourceNode nearest = null;
		float nearestDist = DetectionRange;

		foreach (Node node in nodes)
		{
			if (node is not ResourceNode resource || resource.IsDepleted())
				continue;

			float dist = GlobalPosition.DistanceTo(resource.GlobalPosition);
			if (dist < nearestDist)
			{
				nearestDist = dist;
				nearest = resource;
			}
		}

		return nearest;
	}

	private void ApplyClassStats()
	{
		if (ClassType == UnitClass.Worker)
		{
			MaxHp = 70;
			Damage = 4;
			MoveSpeed = 145f;
		}
		else if (ClassType == UnitClass.Spearman)
		{
			MaxHp = 110;
			Damage = 14;
			MoveSpeed = 155f;
		}

		_hp = MaxHp;
	}

	private void UpdateUnitLabel()
	{
		if (_unitLabel == null)
			return;

		_unitLabel.Text = ClassType == UnitClass.Worker ? "W" : "S";
	}

	public void TakeDamage(int amount)
	{
		_hp -= amount;

		if (_hp < 0)
			_hp = 0;

		UpdateHpUI();

		if (_hp <= 0)
			Die();
	}

	private void Die()
	{
		if (_populationRegistered && GameEconomy.Instance != null)
		{
			GameEconomy.Instance.AddPopulationUsed(-1);
			_populationRegistered = false;
		}

		QueueFree();
	}

	public bool IsDead()
	{
		return _hp <= 0 || !IsInsideTree();
	}
}
