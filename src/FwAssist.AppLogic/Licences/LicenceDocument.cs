namespace FwAssist.AppLogic.Licences;

/// <summary>
/// One licence or notice file, shipped verbatim inside the app as an embedded resource.
/// </summary>
/// <param name="Title">The file's name where it came from, shown as its title.</param>
/// <param name="Resource">The file under <c>Licences/Texts</c>, or the linked LICENSE and OFL.txt.</param>
/// <param name="PackageFile">
/// The same file's name inside the NuGet package it was copied from, or null when it came from
/// elsewhere. <c>ThirdPartyLicencesTests</c> compares the two wherever the package is restored.
/// </param>
public sealed record LicenceDocument(string Title, string Resource, string? PackageFile = null);
