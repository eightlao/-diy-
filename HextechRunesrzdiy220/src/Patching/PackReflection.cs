namespace HextechRunesrzdiy220;

/// <summary>
/// 按名字取原版或本体的非公开成员。取不到时登记到 <see cref="MissingMembers"/>，由启动摘要一次性列出，
/// 调用方按 null 降级，不各自打日志。
/// </summary>
internal static class PackReflection
{
	private const BindingFlags AnyMember = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly object Gate = new();
	private static readonly SortedSet<string> Missing = new(StringComparer.Ordinal);

	internal static IReadOnlyList<string> MissingMembers
	{
		get
		{
			lock (Gate)
			{
				return Missing.ToArray();
			}
		}
	}

	internal static FieldInfo? Field(Type type, string name)
	{
		return Require(type.GetField(name, AnyMember), type, name);
	}

	internal static PropertyInfo? Property(Type type, string name)
	{
		return Require(type.GetProperty(name, AnyMember), type, name);
	}

	internal static MethodInfo? Setter(Type type, string propertyName)
	{
		return Require(type.GetProperty(propertyName, AnyMember)?.GetSetMethod(nonPublic: true), type, $"{propertyName} (setter)");
	}

	internal static MethodInfo? Method(Type type, string name, params Type[] parameterTypes)
	{
		MethodInfo? method = type.GetMethod(name, AnyMember, binder: null, parameterTypes, modifiers: null);
		return Require(method, type, $"{name}({string.Join(", ", parameterTypes.Select(static parameter => parameter.Name))})");
	}

	/// <summary>参数类型不可见（本体 internal）时按参数个数取；同名同参数个数的重载必须唯一。</summary>
	internal static MethodInfo? MethodByArity(Type type, string name, int parameterCount)
	{
		MethodInfo[] matches = type.GetMethods(AnyMember)
			.Where(method => method.Name == name && method.GetParameters().Length == parameterCount)
			.ToArray();
		return Require(matches.Length == 1 ? matches[0] : null, type, $"{name}/{parameterCount}");
	}

	internal static void ReportMissing(string description)
	{
		lock (Gate)
		{
			Missing.Add(description);
		}
	}

	private static T? Require<T>(T? member, Type type, string description) where T : MemberInfo
	{
		if (member == null)
		{
			ReportMissing($"{type.FullName}.{description}");
		}

		return member;
	}
}
