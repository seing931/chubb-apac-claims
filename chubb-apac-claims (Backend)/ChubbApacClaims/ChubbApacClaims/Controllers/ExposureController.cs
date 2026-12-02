using ChubbApacClaims.Application.Abstractions;
using ChubbApacClaims.Application.Exposure;
using Microsoft.AspNetCore.Mvc;

namespace ChubbApacClaims.Controllers
{
    [ApiController]
    [Route("api/exposure")]
    public sealed class ExposureController(IExposureProjectionStore exposureStore) : ControllerBase
    {
        [HttpGet]
        [ProducesResponseType(typeof(IReadOnlyList<ExposureBucket>), StatusCodes.Status200OK)]
        public async Task<ActionResult<IReadOnlyList<ExposureBucket>>> GetExposure(
            [FromQuery] string? marketCode,
            CancellationToken ct)
        {
            var buckets = await exposureStore.GetExposureAsync(marketCode, ct);
            return Ok(buckets);
        }
    }
}

