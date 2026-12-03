namespace FwAssist.Helpers.Strahlenschutz;

/// <summary>One row of a reference section: the key on the left, what it means on the right.</summary>
public sealed record ReferenzZeile(string Schluessel, string Text);
