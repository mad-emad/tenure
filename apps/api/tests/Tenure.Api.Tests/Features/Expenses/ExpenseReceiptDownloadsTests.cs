using System.Net;
using System.Net.Http.Headers;
using Tenure.Api.Common.Files;
using Tenure.Api.Features.Expenses.ExpenseRequests;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Expenses;

[Trait("Kind", "Integration")]
public sealed class ExpenseReceiptDownloadsTests(TestHost host)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Receipt_follows_the_claim_read_rule_and_can_be_removed_by_its_owner()
    {
        var org = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await org.AddPersonAsync(Ct, "Casey Lead");
        var employee = await org.AddPersonAsync(Ct, "Robin Direct", manager: manager);
        var unrelated = await org.AddPersonAsync(Ct, "Frankie Analyst");
        using var owner = await AuthedClient.ForAsync(employee, Ct);
        using var lead = await AuthedClient.ForAsync(manager, Ct);
        using var admin = await AuthedClient.ForAsync(org.Admin, Ct);
        using var outsider = await AuthedClient.ForAsync(unrelated, Ct);
        var category = await org.AddCategoryAsync(Ct);
        var request = await ExpenseTestData.FileAsync(owner, category.Id, org.Today, Ct);
        var item = Assert.Single(request.Items);
        var endpoint = $"/api/v1/expense-requests/{request.Id}/items/{item.Id}/receipts";

        using var file = new ByteArrayContent("%PDF-1.7\nSAMPLE"u8.ToArray());
        file.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        using var form = new MultipartFormDataContent { { file, "file", "sample-receipt.pdf" } };
        using var upload = await owner.PostAsync(endpoint, form, Ct);
        Assert.Equal(HttpStatusCode.Created, upload.StatusCode);
        var receipt = await upload.Content.ReadFromJsonAsync<ExpenseReceiptResponse>(
            ExpenseTestData.Json,
            Ct
        );

        await CheckDownloadsAsync(receipt!.Url, owner, lead, admin, outsider);
        using var removed = await owner.DeleteAsync($"{endpoint}/{receipt.Id}", Ct);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        using var absent = await owner.GetAsync(receipt.Url, Ct);
        Assert.Equal(HttpStatusCode.NotFound, absent.StatusCode);
    }

    [Theory]
    [InlineData("receipt-flight.pdf", FileContent.Pdf)]
    [InlineData("receipt-hotel.png", FileContent.Png)]
    [InlineData("receipt-meal.png", FileContent.Png)]
    [InlineData("receipt-generic.pdf", FileContent.Pdf)]
    public void The_packaged_demo_receipts_are_available(string name, string type) =>
        Assert.Equal(type, SampleFiles.Find($"sample/{name}")?.ContentType);

    private static async Task CheckDownloadsAsync(
        string url,
        HttpClient owner,
        HttpClient manager,
        HttpClient admin,
        HttpClient outsider
    )
    {
        foreach (var viewer in new[] { owner, manager, admin })
        {
            using var response = await viewer.GetAsync(url, Ct);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        }

        using var forbidden = await outsider.GetAsync(url, Ct);
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
    }
}
