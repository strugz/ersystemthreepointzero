using ERFWeb.Api.Security;
using ERFWeb.Application.Features.Administration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERFWeb.Api.Controllers;

/// <summary>System Administrator console: master data (flow 1, step 2). Rows are deactivated; <c>AdminEntriesController</c> deletes one nothing on a report uses.</summary>
[ApiController]
[Route("api/admin/master-data")]
[Authorize(Policy = Policies.SystemAdministrator)]
[Produces("application/json")]
public sealed class AdminMasterDataController(IMasterDataService masterData, IFareModeAdminService fareModes) : ControllerBase
{
    [HttpGet("departments")]
    public async Task<ActionResult<IReadOnlyList<DepartmentDto>>> Departments([FromQuery] bool includeInactive = true, CancellationToken ct = default) =>
        Ok(await masterData.ListDepartmentsAsync(includeInactive, ct));

    [HttpPost("departments")]
    [ProducesResponseType<DepartmentDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<DepartmentDto>> CreateDepartment([FromBody] SaveDepartmentRequest request, CancellationToken ct)
    {
        var created = await masterData.CreateDepartmentAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("departments/{id:long}")]
    public async Task<ActionResult<DepartmentDto>> UpdateDepartment(long id, [FromBody] SaveDepartmentRequest request, CancellationToken ct) =>
        Ok(await masterData.UpdateDepartmentAsync(id, request, ct));

    [HttpGet("cost-centers")]
    public async Task<ActionResult<IReadOnlyList<CostCenterDto>>> CostCenters([FromQuery] bool includeInactive = true, CancellationToken ct = default) =>
        Ok(await masterData.ListCostCentersAsync(includeInactive, ct));

    [HttpPost("cost-centers")]
    [ProducesResponseType<CostCenterDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CostCenterDto>> CreateCostCenter([FromBody] SaveCostCenterRequest request, CancellationToken ct)
    {
        var created = await masterData.CreateCostCenterAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("cost-centers/{id:long}")]
    public async Task<ActionResult<CostCenterDto>> UpdateCostCenter(long id, [FromBody] SaveCostCenterRequest request, CancellationToken ct) =>
        Ok(await masterData.UpdateCostCenterAsync(id, request, ct));

    [HttpGet("currencies")]
    public async Task<ActionResult<IReadOnlyList<CurrencyDto>>> Currencies([FromQuery] bool includeInactive = true, CancellationToken ct = default) =>
        Ok(await masterData.ListCurrenciesAsync(includeInactive, ct));

    [HttpPost("currencies")]
    [ProducesResponseType<CurrencyDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<CurrencyDto>> CreateCurrency([FromBody] SaveCurrencyRequest request, CancellationToken ct)
    {
        var created = await masterData.CreateCurrencyAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("currencies/{code}")]
    public async Task<ActionResult<CurrencyDto>> UpdateCurrency(string code, [FromBody] SaveCurrencyRequest request, CancellationToken ct) =>
        Ok(await masterData.UpdateCurrencyAsync(code, request, ct));

    [HttpGet("sites")]
    public async Task<ActionResult<IReadOnlyList<SiteDto>>> Sites([FromQuery] bool includeInactive = true, CancellationToken ct = default) =>
        Ok(await masterData.ListSitesAsync(includeInactive, ct));

    [HttpPost("sites")]
    [ProducesResponseType<SiteDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<SiteDto>> CreateSite([FromBody] SaveSiteRequest request, CancellationToken ct)
    {
        var created = await masterData.CreateSiteAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("sites/{id:long}")]
    public async Task<ActionResult<SiteDto>> UpdateSite(long id, [FromBody] SaveSiteRequest request, CancellationToken ct) =>
        Ok(await masterData.UpdateSiteAsync(id, request, ct));

    [HttpGet("job-grades")]
    public async Task<ActionResult<IReadOnlyList<JobGradeDto>>> JobGrades([FromQuery] bool includeInactive = true, CancellationToken ct = default) =>
        Ok(await masterData.ListJobGradesAsync(includeInactive, ct));

    [HttpPost("job-grades")]
    [ProducesResponseType<JobGradeDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<JobGradeDto>> CreateJobGrade([FromBody] SaveJobGradeRequest request, CancellationToken ct)
    {
        var created = await masterData.CreateJobGradeAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Changes the label or active flag; the code is fixed once created.</summary>
    [HttpPut("job-grades/{id:long}")]
    public async Task<ActionResult<JobGradeDto>> UpdateJobGrade(long id, [FromBody] SaveJobGradeRequest request, CancellationToken ct) =>
        Ok(await masterData.UpdateJobGradeAsync(id, request, ct));

    [HttpGet("toll-gates")]
    public async Task<ActionResult<IReadOnlyList<TollGateDto>>> TollGates([FromQuery] bool includeInactive = true, CancellationToken ct = default) =>
        Ok(await masterData.ListTollGatesAsync(includeInactive, ct));

    [HttpPost("toll-gates")]
    [ProducesResponseType<TollGateDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TollGateDto>> CreateTollGate([FromBody] SaveTollGateRequest request, CancellationToken ct)
    {
        var created = await masterData.CreateTollGateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("toll-gates/{id:long}")]
    public async Task<ActionResult<TollGateDto>> UpdateTollGate(long id, [FromBody] SaveTollGateRequest request, CancellationToken ct) =>
        Ok(await masterData.UpdateTollGateAsync(id, request, ct));

    [HttpGet("toll-rates")]
    public async Task<ActionResult<IReadOnlyList<TollRateDto>>> TollRates([FromQuery] bool includeInactive = true, CancellationToken ct = default) =>
        Ok(await masterData.ListTollRatesAsync(includeInactive, ct));

    [HttpPost("toll-rates")]
    [ProducesResponseType<TollRateDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<TollRateDto>> CreateTollRate([FromBody] SaveTollRateRequest request, CancellationToken ct)
    {
        var created = await masterData.CreateTollRateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("toll-rates/{id:long}")]
    public async Task<ActionResult<TollRateDto>> UpdateTollRate(long id, [FromBody] SaveTollRateRequest request, CancellationToken ct) =>
        Ok(await masterData.UpdateTollRateAsync(id, request, ct));

    [HttpGet("document-types")]
    public async Task<ActionResult<IReadOnlyList<DocumentTypeDto>>> DocumentTypes([FromQuery] bool includeInactive = true, CancellationToken ct = default) =>
        Ok(await masterData.ListDocumentTypesAsync(includeInactive, ct));

    /// <summary>Adds a "This file is a" upload type (a label; no Finance rule needs it).</summary>
    [HttpPost("document-types")]
    [ProducesResponseType<DocumentTypeDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<DocumentTypeDto>> CreateDocumentType([FromBody] SaveDocumentTypeRequest request, CancellationToken ct)
    {
        var created = await masterData.CreateDocumentTypeAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    /// <summary>Changes the name, hint, order or active flag; the code is fixed and a built-in type stays active.</summary>
    [HttpPut("document-types/{id:long}")]
    public async Task<ActionResult<DocumentTypeDto>> UpdateDocumentType(long id, [FromBody] SaveDocumentTypeRequest request, CancellationToken ct) =>
        Ok(await masterData.UpdateDocumentTypeAsync(id, request, ct));

    [HttpGet("fare-modes")]
    public async Task<ActionResult<IReadOnlyList<FareModeDto>>> FareModes([FromQuery] bool includeInactive = true, CancellationToken ct = default) =>
        Ok(await fareModes.ListAsync(includeInactive, ct));

    [HttpPost("fare-modes")]
    [ProducesResponseType<FareModeDto>(StatusCodes.Status201Created)]
    public async Task<ActionResult<FareModeDto>> CreateFareMode([FromBody] SaveFareModeRequest request, CancellationToken ct)
    {
        var created = await fareModes.CreateAsync(request, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("fare-modes/{id:long}")]
    public async Task<ActionResult<FareModeDto>> UpdateFareMode(long id, [FromBody] SaveFareModeRequest request, CancellationToken ct) =>
        Ok(await fareModes.UpdateAsync(id, request, ct));

    /// <summary>The expense categories are fixed by the R47 form; listed here for the console.</summary>
    [HttpGet("expense-categories")]
    public ActionResult<IReadOnlyList<ExpenseCategoryDto>> ExpenseCategories() =>
        Ok(masterData.ListExpenseCategories());
}
