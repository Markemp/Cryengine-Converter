using CgfConverter.Renderers.USD.Attributes;
using Extensions;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace CgfConverter.Renderers.USD.Models;

public class UsdIntList : UsdAttribute
{
    public List<int> Values { get; set; }

    /// <summary>What each value of a primvar is for ("uniform": a face); null for other attributes.</summary>
    public string? Interpolation { get; set; }

    public UsdIntList(string name, List<int> values, string? interpolation = null) : base(name)
    {
        Values = values;
        Interpolation = interpolation;
    }

    public override string Serialize(int indentLevel)
    {
        var sb = new StringBuilder();
        sb.AppendIndent(indentLevel);

        sb.Append($"int[] {Name} = [");
        sb.AppendJoin(", ", Values.Select(v => $"{v}"));
        sb.Append(']');
        if (Interpolation is not null)
        {
            sb.AppendLine(" (");
            sb.AppendIndent(indentLevel + 1);
            sb.AppendLine($"interpolation = \"{Interpolation}\"");
            sb.AppendIndent(indentLevel);
            sb.Append(')');
        }

        sb.CleanNumbers();

        return sb.ToString();
    }
}
