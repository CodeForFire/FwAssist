using System.Globalization;
using System.Text;
using System.Xml;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Wasserfoerderung;

/// <summary>
/// A Schlauchstrecke as a GPX 1.1 file (#314): the way as one track, and Wasserentnahme, every
/// Verstärkerpumpe and Wasserabgabe as a waypoint each. It holds no times. The names are what an
/// import, such as Lagebuch's, tells the waypoints apart by.
/// </summary>
public static class GpxDatei
{
    private const string Namensraum = "http://www.topografix.com/GPX/1/1";

    /// <param name="name">The name of the track, which says whether it was planned or recorded.</param>
    /// <param name="strecke">The way.</param>
    /// <param name="plan">The pumps on it.</param>
    /// <param name="mitHoehen">Its heights are above sea level; a barometer's are only good against each other.</param>
    public static byte[] Schreibe(string name, Strecke strecke, Pumpenplan plan, bool mitHoehen)
    {
        ArgumentNullException.ThrowIfNull(strecke);
        ArgumentNullException.ThrowIfNull(plan);
        using var datei = new MemoryStream();
        using (var xml = XmlWriter.Create(datei, new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true }))
        {
            xml.WriteStartElement("gpx", Namensraum);
            xml.WriteAttributeString("version", "1.1");
            xml.WriteAttributeString("creator", "FwAssist");

            // The schema wants every waypoint before the track.
            foreach (var (meter, i) in plan.Standorte.Select((m, i) => (m, i)))
            {
                SchreibePunkt(xml, "wpt", strecke.Bei(meter), mitHoehen ? strecke.HoeheBei(meter) : null, i == 0 ? "Wasserentnahme" : $"Verstärkerpumpe {i + 1}");
            }

            SchreibePunkt(xml, "wpt", strecke.Linie[^1], mitHoehen ? strecke.Punkte[^1].Hoehe : null, "Wasserabgabe");

            xml.WriteStartElement("trk", Namensraum);
            xml.WriteElementString("name", Namensraum, name);
            foreach (var teil in Teile(strecke.Punkte))
            {
                xml.WriteStartElement("trkseg", Namensraum);
                foreach (var punkt in teil)
                {
                    SchreibePunkt(xml, "trkpt", punkt.Position, mitHoehen ? punkt.Hoehe : null);
                }

                xml.WriteEndElement();
            }

            xml.WriteEndElement();
            xml.WriteEndElement();
        }

        return datei.ToArray();
    }

    // Cut at every gap. The points across one are only laid on the Luftlinie for their heights: the
    // last of them is where the position came back.
    private static List<List<Streckenpunkt>> Teile(IReadOnlyList<Streckenpunkt> punkte)
    {
        List<List<Streckenpunkt>> teile = [[]];
        for (var i = 0; i < punkte.Count; i++)
        {
            if (!punkte[i].NachLuecke)
            {
                teile[^1].Add(punkte[i]);
            }
            else if (i == punkte.Count - 1 || !punkte[i + 1].NachLuecke)
            {
                teile.Add([punkte[i]]);
            }
        }

        return teile;
    }

    private static void SchreibePunkt(XmlWriter xml, string art, GeoPoint punkt, double? hoehe, string? name = null)
    {
        xml.WriteStartElement(art, Namensraum);
        xml.WriteAttributeString("lat", Zahl(punkt.Latitude, "F7"));
        xml.WriteAttributeString("lon", Zahl(punkt.Longitude, "F7"));
        if (hoehe is { } h)
        {
            xml.WriteElementString("ele", Namensraum, Zahl(h, "F1"));
        }

        if (name is not null)
        {
            xml.WriteElementString("name", Namensraum, name);
        }

        xml.WriteEndElement();
    }

    private static string Zahl(double zahl, string format) => zahl.ToString(format, CultureInfo.InvariantCulture);
}
