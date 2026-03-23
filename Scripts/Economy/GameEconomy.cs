using Godot;

public partial class GameEconomy : Node
{
	public static GameEconomy Instance { get; private set; }

	[Export] public int StartingGold = 300;
	[Export] public int StartingLumber = 200;
	[Export] public int StartingPopulationCap = 10;

	public int Gold { get; private set; }
	public int Lumber { get; private set; }
	public int PopulationUsed { get; private set; }
	public int PopulationCap { get; private set; }

	private Label _resourceLabel;

	public override void _Ready()
	{
		Instance = this;
		Gold = StartingGold;
		Lumber = StartingLumber;
		PopulationCap = StartingPopulationCap;
		PopulationUsed = 0;
		UpdateLabel();
	}

	public void BindLabel(Label label)
	{
		_resourceLabel = label;
		UpdateLabel();
	}

	public bool TrySpend(int goldCost, int lumberCost)
	{
		if (Gold < goldCost || Lumber < lumberCost)
			return false;

		Gold -= goldCost;
		Lumber -= lumberCost;
		UpdateLabel();
		return true;
	}

	public void AddGold(int amount)
	{
		if (amount <= 0)
			return;

		Gold += amount;
		UpdateLabel();
	}

	public void AddLumber(int amount)
	{
		if (amount <= 0)
			return;

		Lumber += amount;
		UpdateLabel();
	}

	public bool HasPopulationSpace(int amount)
	{
		return PopulationUsed + amount <= PopulationCap;
	}

	public void AddPopulationUsed(int amount)
	{
		PopulationUsed = Mathf.Max(0, PopulationUsed + amount);
		UpdateLabel();
	}

	public void AddPopulationCap(int amount)
	{
		PopulationCap = Mathf.Max(0, PopulationCap + amount);
		UpdateLabel();
	}

	private void UpdateLabel()
	{
		if (_resourceLabel == null)
			return;

		_resourceLabel.Text = $"Gold: {Gold}   Lumber: {Lumber}   Pop: {PopulationUsed}/{PopulationCap}   Q:Worker  W:Spearman";
	}
}
