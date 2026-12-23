namespace HextechRunes;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class HextechPatchAttribute : Attribute
{
	public HextechPatchAttribute(string id, string feature) { Id = id; Feature = feature; }
	public string Id { get; }
	public string Feature { get; }
	public Type? Rune { get; init; }
	public Type[]? Runes { get; init; }
	public bool Optional { get; init; }
	public bool CopiesVanillaLogic { get; init; }
}
