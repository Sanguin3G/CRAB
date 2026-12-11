namespace Crab.Web.Components.Shared;

public static class CrmLabels
{
    /// <summary>Turns CRM enum names such as "TermDeposit" into "Term deposit"; plain labels pass through.</summary>
    public static string DisplayLabel(string label)
    {
        if (string.IsNullOrEmpty(label) || label.Contains(' '))
        {
            return label;
        }

        var builder = new System.Text.StringBuilder(label.Length + 4);
        for (var i = 0; i < label.Length; i++)
        {
            var c = label[i];
            if (i > 0 && char.IsUpper(c) && char.IsLower(label[i - 1]))
            {
                builder.Append(' ').Append(char.ToLowerInvariant(c));
            }
            else
            {
                builder.Append(c);
            }
        }

        return builder.ToString();
    }
}
