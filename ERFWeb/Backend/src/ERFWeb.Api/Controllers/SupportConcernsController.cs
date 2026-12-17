using ERFWeb.Application.Common;
using ERFWeb.Application.Features.Support;
using ERFWeb.Domain.Support;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ERFWeb.Api.Controllers;

/// <summary>
/// Contact IMS: concerns sent from the Help page to the recipients set on the Rules page, by SMS and email.
/// Any signed-in user sends and follows their own; who may answer (a recipient of the concern's category, or the
/// System Administrator) is checked in the service, since a recipient is a Rules page setting, not a role.
/// Only the office line for the sign-in page is anonymous.
/// </summary>
[ApiController]
[Route("api/support")]
[Authorize]
[Produces("application/json")]
public sealed class SupportConcernsController(ISupportConcernService support) : ControllerBase
{
    /// <summary>The IMS office line for the sign-in page; empty while Contact IMS is off.</summary>
    [HttpGet("contact")]
    [AllowAnonymous]
    [ProducesResponseType<SupportContactDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SupportContactDto>> Contact(CancellationToken ct) =>
        Ok(await support.GetContactAsync(ct));

    [HttpGet("options")]
    [ProducesResponseType<SupportOptionsDto>(StatusCodes.Status200OK)]
    public async Task<ActionResult<SupportOptionsDto>> Options(CancellationToken ct) =>
        Ok(await support.GetOptionsAsync(ct));

    [HttpGet("concerns")]
    [ProducesResponseType<PagedResult<SupportConcernListItemDto>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PagedResult<SupportConcernListItemDto>>> List(
        [FromQuery] ConcernListView view = ConcernListView.Mine,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PagedRequest.DefaultPageSize,
        CancellationToken ct = default) =>
        Ok(await support.ListAsync(new ConcernListQuery { View = view, Page = page, PageSize = pageSize }, ct));

    [HttpGet("concerns/{id:long}")]
    [ProducesResponseType<SupportConcernDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SupportConcernDto>> Get(long id, CancellationToken ct) =>
        Ok(await support.GetAsync(id, ct));

    /// <summary>Sends a concern without screenshots; 503 while Contact IMS is off, 400 past the daily limit.</summary>
    [HttpPost("concerns")]
    [Consumes("application/json")]
    [ProducesResponseType<SupportConcernDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SupportConcernDto>> Submit([FromBody] SubmitConcernRequest request, CancellationToken ct) =>
        Ok(await support.SubmitAsync(request, null, ct));

    /// <summary>
    /// Sends a concern with up to three screenshots (multipart). The screenshots go only with the IMS email and are
    /// never stored; too many or too large ones are refused before they are read.
    /// </summary>
    [HttpPost("concerns")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(ScreenshotRequestLimit)]
    [ProducesResponseType<SupportConcernDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SupportConcernDto>> SubmitWithScreenshots([FromForm] SubmitConcernForm form, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(form);
        var files = form.Screenshots ?? [];
        if (files.Count > SupportScreenshotRules.MaxCount)
        {
            throw new ValidationException("screenshots", SupportScreenshotRules.TooManyMessage);
        }

        if (files.Any(f => f.Length > SupportScreenshotRules.MaxBytes))
        {
            throw new ValidationException("screenshots", SupportScreenshotRules.TooLargeMessage);
        }

        var screenshots = new List<byte[]>(files.Count);
        foreach (var file in files)
        {
            await using var stream = new MemoryStream();
            await file.CopyToAsync(stream, ct);
            screenshots.Add(stream.ToArray());
        }

        var request = new SubmitConcernRequest(form.Category, form.Subject, form.Message, form.ReportId, form.Page, form.AppVersion);
        return Ok(await support.SubmitAsync(request, screenshots, ct));
    }

    /// <summary>Three 2 MB screenshots plus the form fields.</summary>
    private const long ScreenshotRequestLimit = (SupportScreenshotRules.MaxCount * SupportScreenshotRules.MaxBytes) + (512 * 1024);

    [HttpPost("concerns/{id:long}/replies")]
    [ProducesResponseType<SupportConcernDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SupportConcernDto>> Reply(long id, [FromBody] ReplyConcernRequest request, CancellationToken ct) =>
        Ok(await support.ReplyAsync(id, request, ct));

    [HttpPost("concerns/{id:long}/close")]
    [ProducesResponseType<SupportConcernDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<SupportConcernDto>> Close(long id, [FromBody] CloseConcernRequest request, CancellationToken ct) =>
        Ok(await support.CloseAsync(id, request, ct));

    [HttpPost("concerns/{id:long}/fwms-ttp")]
    [ProducesResponseType<SupportConcernDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<SupportConcernDto>> RecordInFwms(long id, CancellationToken ct) =>
        Ok(await support.RecordInFwmsAsync(id, ct));
}

/// <summary>The multipart form of a concern with screenshots: the fields of <see cref="SubmitConcernRequest"/> plus the files.</summary>
public sealed class SubmitConcernForm
{
    public ConcernCategory Category { get; set; }

    public string? Subject { get; set; }

    public string? Message { get; set; }

    public Guid? ReportId { get; set; }

    public string? Page { get; set; }

    public string? AppVersion { get; set; }

    public List<IFormFile>? Screenshots { get; set; }
}
