using Godot;

public partial class TownHall : StaticBody2D
{
	[Export] public PackedScene UnitScene;
	[Export] public Vector2 SpawnOffset = new Vector2(90f, 0f);
	[Export] public float WorkerTrainTime = 2.0f;
	[Export] public int WorkerGoldCost = 50;
	[Export] public int WorkerLumberCost = 0;

	private readonly RandomNumberGenerator _rng = new();
	private int _workerQueue = 0;
	private double _trainTimer = 0.0;

	public override void _Ready()
	{
		AddToGroup("player_town_halls");

		if (UnitScene == null)
			UnitScene = GD.Load<PackedScene>("res://Scenes/Units/Unit.tscn");

		_rng.Randomize();
	}

	public override void _Process(double delta)
	{
		if (_workerQueue <= 0)
			return;

		_trainTimer -= delta;
		if (_trainTimer > 0.0)
			return;

		if (TrySpawnWorker())
			_workerQueue--;

		if (_workerQueue > 0)
			_trainTimer = WorkerTrainTime;
	}

	public bool QueueWorker()
	{
		if (GameEconomy.Instance == null)
			return false;

		if (!GameEconomy.Instance.HasPopulationSpace(1))
			return false;

		if (!GameEconomy.Instance.TrySpend(WorkerGoldCost, WorkerLumberCost))
			return false;

		_workerQueue++;
		if (_workerQueue == 1)
			_trainTimer = WorkerTrainTime;

		return true;
	}

	private bool TrySpawnWorker()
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
		unit.ClassType = Unit.UnitClass.Worker;
		unit.GlobalPosition = GlobalPosition + SpawnOffset + new Vector2(_rng.RandfRange(-12f, 12f), _rng.RandfRange(-12f, 12f));
		unitsNode.AddChild(unit);
		return true;
	}
}
