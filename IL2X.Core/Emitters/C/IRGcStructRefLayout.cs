using IL2X.Core.TypeSystem;

namespace IL2X.Core.Emitters.C;

/// <summary>
/// Layout of managed-ref leaves inside structs for PortableGC, including
/// <see cref="ResolvedType.InlineArrayLength"/> expansion (<c>f_t</c> + <c>il2x_more[]</c>).
/// </summary>
internal static class IRGcStructRefLayout
{
	internal static bool IsGcTrackedField(ResolvedType fieldType) =>
		fieldType.IsObjectReference || fieldType.Kind == ResolvedTypeKind.ByRef;

	/// <summary>Number of pointer-sized GC leaves a struct value contributes to a typed root or type map.</summary>
	public static int CountLeaves(ResolvedType structType)
	{
		int count = 0;
		foreach (var field in structType.InstanceFields)
		{
			if (IsGcTrackedField(field.FieldType))
			{
				int length = structType.InlineArrayLength > 1 ? structType.InlineArrayLength : 1;
				count += length;
			}
			else if (field.FieldType.Kind == ResolvedTypeKind.Struct && field.FieldType.ContainsReferences)
			{
				// the elements of an inline array of structs hold their references each
				int length = structType.InlineArrayLength > 1 ? structType.InlineArrayLength : 1;
				count += length * CountLeaves(field.FieldType);
			}
		}
		return count;
	}

	/// <summary>
	/// C offsetof expressions for every GC leaf of <paramref name="structType"/>
	/// (relative to a value of C type <paramref name="cTypeName"/>).
	/// </summary>
	public static void AppendOffsetExpressions(
		ResolvedType structType,
		string cTypeName,
		CNames names,
		List<string> offsets)
	{
		foreach (var field in structType.InstanceFields)
		{
			string fieldOffset = "offsetof(" + cTypeName + ", " + names.Field(field) + ")";
			if (IsGcTrackedField(field.FieldType))
			{
				int length = structType.InlineArrayLength > 1 ? structType.InlineArrayLength : 1;
				string elementSize = "sizeof(" + names.CType(field.FieldType) + ")";
				for (int i = 0; i != length; ++i)
				{
					if (i == 0) offsets.Add("(il2x_u32)(" + fieldOffset + ")");
					else offsets.Add("(il2x_u32)(" + fieldOffset + " + " + i.ToString(System.Globalization.CultureInfo.InvariantCulture) + " * " + elementSize + ")");
				}
			}
			else if (field.FieldType.Kind == ResolvedTypeKind.Struct && field.FieldType.ContainsReferences)
			{
				var nested = new List<string>();
				AppendOffsetExpressions(field.FieldType, names.CType(field.FieldType), names, nested);
				int length = structType.InlineArrayLength > 1 ? structType.InlineArrayLength : 1;
				string elementSize = "sizeof(" + names.CType(field.FieldType) + ")";
				for (int i = 0; i != length; ++i)
				{
					string elementOffset = i == 0 ? fieldOffset : fieldOffset + " + " + i.ToString(System.Globalization.CultureInfo.InvariantCulture) + " * " + elementSize;
					foreach (string leaf in nested)
						offsets.Add("(il2x_u32)(" + elementOffset + ") + (" + leaf + ")");
				}
			}
		}
	}

	/// <summary>C member-access expressions for every GC leaf under <paramref name="prefix"/>.</summary>
	public static void AppendFieldAccesses(
		ResolvedType structType,
		string prefix,
		CNames names,
		List<string> accesses)
	{
		foreach (var field in structType.InstanceFields)
		{
			string first = prefix + "." + names.Field(field);
			if (IsGcTrackedField(field.FieldType))
			{
				int length = structType.InlineArrayLength > 1 ? structType.InlineArrayLength : 1;
				accesses.Add(first);
				for (int i = 1; i < length; ++i)
					accesses.Add(prefix + ".il2x_more[" + (i - 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + "]");
			}
			else if (field.FieldType.Kind == ResolvedTypeKind.Struct && field.FieldType.ContainsReferences)
			{
				int length = structType.InlineArrayLength > 1 ? structType.InlineArrayLength : 1;
				AppendFieldAccesses(field.FieldType, first, names, accesses);
				for (int i = 1; i < length; ++i)
					AppendFieldAccesses(field.FieldType, prefix + ".il2x_more[" + (i - 1).ToString(System.Globalization.CultureInfo.InvariantCulture) + "]", names, accesses);
			}
		}
	}
}
