using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Files;

namespace Tenure.Api.Features.Demo;

/// <summary>The field a demo organization picks a sample file for (09-demo.md DEMO-43).</summary>
public enum DemoSamplePurpose
{
    /// <summary>A profile or asset picture.</summary>
    Picture,

    /// <summary>An employee document: identity papers, a contract, a certificate.</summary>
    EmployeeDocument,

    /// <summary>An organization document or an announcement attachment.</summary>
    OrganizationDocument,

    /// <summary>An expense receipt.</summary>
    Receipt,

    /// <summary>An offer document.</summary>
    OfferDocument,

    /// <summary>The employee import spreadsheet (DEMO-45).</summary>
    EmployeeImport,
}

/// <summary>
/// <c>GET /api/v1/demo/samples?purpose=</c> (09-demo.md DEMO-43, DEMO-44): the built-in sample
/// files that suit a field, for the "Choose a sample file" picker of a demo organization.
/// </summary>
public static class ListDemoSamples
{
    public sealed record Sample(string Key, string Name, string ContentType);

    private static readonly (DemoSamplePurpose Purpose, string File, string Name)[] Catalogue =
    [
        (DemoSamplePurpose.Picture, "avatar-1.png", "Sample photo 1"),
        (DemoSamplePurpose.Picture, "avatar-2.png", "Sample photo 2"),
        (DemoSamplePurpose.Picture, "avatar-3.png", "Sample photo 3"),
        (DemoSamplePurpose.Picture, "avatar-4.png", "Sample photo 4"),
        (DemoSamplePurpose.EmployeeDocument, "passport.png", "Passport"),
        (DemoSamplePurpose.EmployeeDocument, "id-card.png", "ID card"),
        (DemoSamplePurpose.EmployeeDocument, "contract.pdf", "Contract"),
        (DemoSamplePurpose.EmployeeDocument, "certificate.pdf", "Certificate"),
        (DemoSamplePurpose.OrganizationDocument, "handbook.pdf", "Handbook"),
        (DemoSamplePurpose.OrganizationDocument, "policy.pdf", "Policy"),
        (DemoSamplePurpose.Receipt, "receipt-flight.pdf", "Flight receipt"),
        (DemoSamplePurpose.Receipt, "receipt-hotel.png", "Hotel receipt"),
        (DemoSamplePurpose.Receipt, "receipt-meal.png", "Meal receipt"),
        (DemoSamplePurpose.Receipt, "receipt-generic.pdf", "General receipt"),
        (DemoSamplePurpose.OfferDocument, "offer-letter.pdf", "Offer letter"),
        (DemoSamplePurpose.OfferDocument, "contract.pdf", "Contract"),
        (DemoSamplePurpose.EmployeeImport, "new-hires.xlsx", "New hires"),
    ];

    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group
            .MapGet("samples", Handle)
            .WithName(nameof(ListDemoSamples))
            .RequireAuthorization(Policies.DemoOrganization);

    internal static Ok<IReadOnlyList<Sample>> Handle(DemoSamplePurpose purpose) =>
        TypedResults.Ok(For(purpose));

    /// <summary>The samples of one purpose that ship with this build, in the catalogue's order.</summary>
    public static IReadOnlyList<Sample> For(DemoSamplePurpose purpose) =>
        [
            .. Catalogue
                .Where(c => c.Purpose == purpose)
                .Select(c => (c.Name, File: SampleFiles.Find(DiskFileStore.SamplePrefix + c.File)))
                .Where(c => c.File is not null)
                .Select(c => new Sample(c.File!.Key, c.Name, c.File.ContentType)),
        ];

    /// <summary>Every file name the catalogue names (DEMO-44), for the test that each one ships.</summary>
    public static IEnumerable<string> Files =>
        Catalogue.Select(c => c.File).Distinct(StringComparer.Ordinal);
}
