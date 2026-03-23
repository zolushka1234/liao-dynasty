using Godot;

public partial class House : StaticBody2D
{
	[Export] public int PopulationCapBonus = 5;
	private bool _registered = false;

	public override void _Ready()
	{
		if (GameEconomy.Instance == null)
			return;

		GameEconomy.Instance.AddPopulationCap(PopulationCapBonus);
		_registered = true;
	}

	public override void _ExitTree()
	{
		if (!_registered || GameEconomy.Instance == null)
			return;

		GameEconomy.Instance.AddPopulationCap(-PopulationCapBonus);
		_registered = false;
	}
}
