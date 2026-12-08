using System.IO.Compression;
using System.Net;
using System.Net.Http.Json;
using OmidBank.BackOffice.Identity.Client;
using OmidBank.FacilityContracts.Api.Contracts;

namespace OmidBank.FacilityContracts.Tests;

public class ContractEndpointTests
{
    private static readonly string[] All = [ContractEndpoints.ViewKey, ContractEndpoints.DownloadKey];

    private sealed record PageDto(List<FacilityContract> Items, int Total, int Page, int PageSize);

    private sealed record BranchItem(string Code, string Name, string Display);

    [Theory]
    [InlineData(PanelScope.Global, null, null)]       // ادمین / شعبهٔ دیجیتال
    [InlineData(PanelScope.Global, null, "001")]
    [InlineData(PanelScope.Branch, "110", null)]      // کاربر شعبه: فقط شعبهٔ خودش
    [InlineData(PanelScope.Branch, "110", "001")]     // دستکاری فیلتر شعبه
    [InlineData(PanelScope.Branch, null, null)]       // نقش شعبه بدون کد شعبه
    [InlineData(PanelScope.Company, "C-1", null)]
    public async Task List_is_limited_to_the_users_scope(PanelScope scope, string? scopeId, string? branchFilter)
    {
        var rows = SampleFacilityContractSource.Rows;
        var expected = scope switch
        {
            PanelScope.Global => rows.Count(r => branchFilter is null || r.BranchCode == branchFilter),
            PanelScope.Branch when scopeId is not null && (branchFilter is null || branchFilter == scopeId) =>
                rows.Count(r => r.BranchCode == scopeId),
            _ => 0
        };
        var (app, client) = ContractsApp.For(scope, scopeId, keys: All);
        using (app)
        {
            var page = await client.GetFromJsonAsync<PageDto>(
                "api/v1/facility-contracts?pageSize=100" + (branchFilter is null ? "" : "&branchCode=" + branchFilter));
            Assert.Equal(expected, page!.Total);
            Assert.All(page.Items, c => Assert.True(scope == PanelScope.Global || c.BranchCode == scopeId));
        }
    }

    [Fact]
    public void Sample_data_covers_every_branch_and_type()
    {
        var rows = SampleFacilityContractSource.Rows;
        Assert.True(rows.Length >= 30);
        Assert.Equal(4, rows.Select(r => r.BranchCode).Distinct().Count());
        Assert.Equal(3, rows.Select(r => r.FacilityTypeCode).Distinct().Count());
        Assert.Equal(rows.Length, rows.Select(r => r.Id).Distinct().Count());
        Assert.Contains(rows.GroupBy(r => r.NationalCode), g => g.Count() > 1);
    }

    [Fact]
    public async Task The_last_possible_page_is_empty_not_page_one()
    {
        // QA FCN-20: (page - 1) * pageSize overflowed and answered page 1.
        var (app, client) = ContractsApp.For(PanelScope.Global, null, keys: All);
        using (app)
        {
            var page = await client.GetFromJsonAsync<PageDto>($"api/v1/facility-contracts?page={int.MaxValue}&pageSize=100");
            Assert.Empty(page!.Items);
        }
    }

    [Fact]
    public async Task A_page_that_is_not_a_number_is_400()
    {
        // QA FCN-22: was 500 in Development.
        var (app, client) = ContractsApp.For(PanelScope.Global, null, keys: All);
        using (app)
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("api/v1/facility-contracts?page=abc")).StatusCode);
    }

    [Fact]
    public async Task Paging_returns_the_requested_page()
    {
        var (app, client) = ContractsApp.For(PanelScope.Global, null, keys: All);
        using (app)
        {
            var page = await client.GetFromJsonAsync<PageDto>("api/v1/facility-contracts?page=2&pageSize=10");
            Assert.Equal(SampleFacilityContractSource.Rows.Length, page!.Total);
            Assert.Equal(10, page.Items.Count);
            Assert.Equal(SampleFacilityContractSource.Rows[10].Id, page.Items[0].Id);
        }
    }

    [Fact]
    public async Task Filters_combine()
    {
        var (app, client) = ContractsApp.For(PanelScope.Global, null, keys: All);
        using (app)
        {
            var page = await client.GetFromJsonAsync<PageDto>(
                "api/v1/facility-contracts?facilityType=NEGIN-OMID&nationalCode=0012345678");
            Assert.Equal(["CN-1001", "CN-1003"], page!.Items.Select(c => c.ContractNumber).Order());
        }
    }

    [Fact]
    public async Task Without_view_key_is_403()
    {
        var (app, client) = ContractsApp.For(PanelScope.Global, null, keys: ContractEndpoints.DownloadKey);
        using (app)
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("api/v1/facility-contracts")).StatusCode);
    }

    [Fact]
    public async Task Without_download_key_file_is_403()
    {
        var (app, client) = ContractsApp.For(PanelScope.Global, null, keys: ContractEndpoints.ViewKey);
        using (app)
            Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("api/v1/facility-contracts/c-1/file")).StatusCode);
    }

    [Fact]
    public async Task Download_returns_pdf_with_contract_number_name()
    {
        var (app, client) = ContractsApp.For(PanelScope.Branch, "001", keys: All);
        using (app)
        {
            var response = await client.GetAsync("api/v1/facility-contracts/c-1/file");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/pdf", response.Content.Headers.ContentType!.MediaType);
            Assert.Equal("CN-1001.pdf", response.Content.Headers.ContentDisposition!.FileName);
        }
    }

    [Fact]
    public async Task Other_branchs_contract_is_404_not_403()
    {
        var (app, client) = ContractsApp.For(PanelScope.Branch, "002", keys: All);
        using (app)
            Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("api/v1/facility-contracts/c-1/file")).StatusCode);
    }

    [Fact]
    public async Task Archive_needs_national_code()
    {
        var (app, client) = ContractsApp.For(PanelScope.Global, null, keys: All);
        using (app)
            Assert.Equal(HttpStatusCode.BadRequest, (await client.GetAsync("api/v1/facility-contracts/archive")).StatusCode);
    }

    [Fact]
    public async Task Archive_has_all_contracts_of_the_person_in_scope()
    {
        var (app, client) = ContractsApp.For(PanelScope.Branch, "001", keys: All);
        using (app)
        {
            var response = await client.GetAsync("api/v1/facility-contracts/archive?nationalCode=0012345678");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("application/zip", response.Content.Headers.ContentType!.MediaType);

            using var zip = new ZipArchive(new MemoryStream(await response.Content.ReadAsByteArrayAsync()));
            // c-3 در شعبهٔ 110 است و نباید در zip کاربر شعبهٔ 001 باشد.
            Assert.Equal(["CN-1001.pdf", "CN-1002.pdf"], zip.Entries.Select(e => e.FullName).Order());
        }
    }

    [Fact]
    public async Task Archive_over_file_limit_is_refused()
    {
        var (app, client) = ContractsApp.For(PanelScope.Global, null, maxFiles: 2, keys: All);
        using (app)
            Assert.Equal(HttpStatusCode.BadRequest,
                (await client.GetAsync("api/v1/facility-contracts/archive?nationalCode=0012345678")).StatusCode);
    }

    [Fact]
    public async Task Downloads_are_rate_limited_per_user()
    {
        var (app, client) = ContractsApp.For(PanelScope.Global, null, downloadsPerMinute: 2, keys: All);
        using (app)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("api/v1/facility-contracts/c-1/file")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("api/v1/facility-contracts/c-1/file")).StatusCode);
            Assert.Equal(HttpStatusCode.TooManyRequests, (await client.GetAsync("api/v1/facility-contracts/c-1/file")).StatusCode);
        }
    }

    [Theory]
    [InlineData(PanelScope.Global, null, 4)]
    [InlineData(PanelScope.Branch, "002", 1)]
    public async Task Branch_filter_shows_code_and_name(PanelScope scope, string? scopeId, int expected)
    {
        var (app, client) = ContractsApp.For(scope, scopeId, keys: All);
        using (app)
        {
            var branches = await client.GetFromJsonAsync<List<BranchItem>>("api/v1/facility-contracts/branches");
            Assert.Equal(expected, branches!.Count);
            Assert.Contains(branches, b => b.Display == (scopeId == "002" ? "002 شعبه ونک" : "001 شعبه مرکزی"));
        }
    }

    /// <summary>QA FCN-09: the sample file is a real PDF whose cross-reference table points at its objects.</summary>
    [Fact]
    public void Sample_file_is_a_valid_pdf()
    {
        var text = System.Text.Encoding.ASCII.GetString(SampleFacilityContractSource.Pdf("c-1"));

        Assert.StartsWith("%PDF-1.4\n", text);
        Assert.EndsWith("%%EOF\n", text);
        Assert.Contains("(Sample facility contract c-1)", text);
        var xref = int.Parse(text.Split("startxref\n")[1].Split('\n')[0]);
        Assert.StartsWith("xref\n0 6\n", text[xref..]);
        var offsets = text[xref..].Split('\n').Skip(3).Take(5).Select(line => int.Parse(line[..10])).ToList();
        Assert.All(offsets.Select((offset, i) => (offset, i)), o => Assert.StartsWith($"{o.i + 1} 0 obj\n", text[o.offset..]));
    }

    /// <summary>QA EDG-10: readiness is mapped like in the other services, without sign-in.</summary>
    [Fact]
    public async Task Ready_health_answers_without_sign_in()
    {
        using var app = new ContractsApp(new FakeBackOfficeIdentity());
        using var client = app.CreateClient();

        var response = await client.GetAsync("health/ready");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("CN-1/2", "CN-1_2.pdf")]
    [InlineData("..", "contract.pdf")]
    public void File_names_are_safe(string contractNumber, string expected) =>
        Assert.Equal(expected, FacilityContractService.SafeFileName(contractNumber));
}
