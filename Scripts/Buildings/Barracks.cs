using Godot;

public partial class Barracks : StaticBody2D
{
	[Export] public PackedScene UnitScene;
	[Export] public Vector2 SpawnOffset = new Vector2(85f, 0f);
	[Export] public float SpearmanTrainTime = 3.0f;
	[Export] public int SpearmanGoldCost = 80;
	[Export] public int SpearmanLumberCost = 30;

	private readonly RandomNumberGenerator _rng = new();
	private int _spearmanQueue = 0;
	private double _trainTimer = 0.0;

	public override void _Ready()
	{
		AddToGroup("player_barracks");

		if (UnitScene == null)
			UnitScene = GD.Load<PackedScene>("res://Scenes/Units/Unit.tscn");

		_rng.Randomize();
	}

	public override void _Process(double delta)
	{
		if (_spearmanQueue <= 0)
			return;

		_trainTimer -= delta;
		if (_trainTimer > 0.0)
			return;

		if (TrySpawnSpearman())
			_spearmanQueue--;

		if (_spearmanQueue > 0)
			_trainTimer = SpearmanTrainTime;
	}

	public bool QueueSpearman()
	{
		if (GameEconomy.Instance == null)
			return false;

		if (!GameEconomy.Instance.HasPopulationSpace(1))
			return false;

		if (!GameEconomy.Instance.TrySpend(SpearmanGoldCost, SpearmanLumberCost))
			return false;

		_spearmanQueue++;
		if (_spearmanQueue == 1)
			_trainTimer = SpearmanTrainTime;

		return true;
	}

	private bool TrySpawnSpearman()
	{
		if (UnitScene == null || GameEconomy.Instance == null || !GameEconomy.Instance.HasPopulationSpace(1))
			return false;

		Node instance = UnitScene.Instantiate();
		if (instance is not Unit unit)
		{
			instance.QueueFree();
			return false;
		}

		Node unitsNode = GetNodeOrNull("/root/Main/Units");
		if (unitsNode == null)
		{
			instance.QueueFree();
			return false;
		}

		unit.Team = Unit.TeamType.Player;
		unit.ClassType = Unit.UnitClass.Spearman;
		unit.GlobalPosition = GlobalPosition + SpawnOffset + new Vector2(_rng.RandfRange(-12f, 12f), _rng.RandfRange(-12f, 12f));
		unitsNode.AddChild(unit);
		return true;
	}
}
