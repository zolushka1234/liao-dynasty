using Godot;

public partial class Unit : CharacterBody2D
{
	public enum TeamType
	{
		Player,
		Enemy
	}

	[Export] public TeamType Team = TeamType.Player;
	[Export] public float MoveSpeed = 150f;
	[Export] public int MaxHp = 100;
	[Export] public int Damage = 10;
	[Export] public float AttackRange = 45f;
	[Export] public float AttackCooldown = 0.6f;
	[Export] public float DetectionRange = 220f;

	private int _hp;
	private Vector2 _targetPosition;
	private bool _isMoving = false;
	private bool _isSelected = false;

	private Unit _attackTarget;
	private double _attackTimer = 0.0;

	private Polygon2D _body;
	private Polygon2D _selectionRing;
	private ProgressBar _hpBar;
	private Label _hpLabel;

	public override void _Ready()
	{
		_hp = MaxHp;
		_targetPosition = GlobalPosition;

		_body = GetNodeOrNull<Polygon2D>("Polygon2D");
		_selectionRing = GetNodeOrNull<Polygon2D>("SelectionRing");
		_hpBar = GetNodeOrNull<ProgressBar>("HpBar");
		_hpLabel = GetNodeOrNull<Label>("HpLabel");

		UpdateSelectionVisual();
		UpdateTeamColor();
		UpdateHpUI();

		AddToGroup("units");

		if (Team == TeamType.Player)
			AddToGroup("player_units");
		else
			AddToGroup("enemy_units");
	}

	public override void _PhysicsProcess(double delta)
	{
		_attackTimer -= delta;

		if (Team == TeamType.Enemy)
		{
			if (_attackTarget == null || !IsInstanceValid(_attackTarget) || _attackTarget.IsDead())
			{
				_attackTarget = FindNearestEnemyTarget();
			}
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
				Vector2 dir = (_attackTarget.GlobalPosition - GlobalPosition).Normalized();
				Velocity = dir * MoveSpeed;
			}

			MoveAndSlide();
			return;
		}

		if (_isMoving)
		{
			Vector2 toTarget = _targetPosition - GlobalPosition;

			if (toTarget.Length() > 5f)
			{
				Velocity = toTarget.Normalized() * MoveSpeed;
			}
			else
			{
				Velocity = Vector2.Zero;
				_isMoving = false;
			}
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
		QueueFree();
	}

	public bool IsDead()
	{
		return _hp <= 0 || !IsInsideTree();
	}
}
