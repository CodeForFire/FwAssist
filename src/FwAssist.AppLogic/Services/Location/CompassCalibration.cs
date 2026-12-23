namespace FwAssist.AppLogic.Services.Location;

/// <summary>Whether the compass can be trusted, as far as the phone can tell.</summary>
public enum CompassCalibration
{
    /// <summary>The phone has not said.</summary>
    Unknown,

    /// <summary>Not to be trusted: the phone needs calibrating, or metal nearby bends the field.</summary>
    Poor,

    /// <summary>Calibrated.</summary>
    Good,
}
