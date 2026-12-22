namespace FwAssist.AppLogic.Services.Map;

/// <summary>
/// The screen size of a flag marker: a mast <see cref="MastLength"/> pixels high whose foot is the
/// water point, carrying a body <see cref="BodyHeight"/> high that grows to the right.
/// <see cref="NominalWidth"/> is how wide a body with four digits comes out, which is what a tap
/// counts on, since the tap does not measure text. A flag that carries a number, as the hydrants of
/// the Hydrantenkarte's list do, is <see cref="NumberWidth"/> wider (#213). A flag without text,
/// as every flag is while a water point's card is open, is only <see cref="BareWidth"/> wide (#261).
/// </summary>
public sealed record WaterPointFlag(double MastLength, double BodyHeight, double NominalWidth, double NumberWidth)
{
    /// <summary>How much white a flag without text keeps after its field.</summary>
    public const double EmptyTextWidth = 2;

    /// <summary>The coloured field at the body's left that carries the glyph.</summary>
    public double FieldWidth => Math.Round(BodyHeight * 0.9);

    /// <summary>The body of a flag that carries no text: the field and a sliver of white.</summary>
    public double BareWidth => FieldWidth + EmptyTextWidth;
}
