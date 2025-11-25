using EgitimPlatformu.Models.Entities;
using EgitimPlatformu.Models.ViewModels.Progress;
using EgitimPlatformu.Services.Abstract;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Threading.Tasks;

namespace EgitimPlatformu.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class ProgressController : ControllerBase
    {
        private readonly IProgressService _progressService;
        private readonly UserManager<User> _userManager;
        private readonly ILogger<ProgressController> _logger;

        public ProgressController(
            IProgressService progressService,
            UserManager<User> userManager,
            ILogger<ProgressController> logger)
        {
            _progressService = progressService;
            _userManager = userManager;
            _logger = logger;
        }

        [HttpPost("updatevideo")]
        public async Task<IActionResult> UpdateVideoProgress([FromBody] UpdateVideoProgressRequestModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized(new { message = "Kullanıcı bulunamadı." });

            _logger.LogInformation("API UpdateVideoProgress from User: {UId}, Video: {VId}, Pos: {Pos}, TimeOnPageΔ: {PDelta}, CompOverride: {CompO}",
                user.Id, model.VideoId, model.LastWatchedPositionSeconds, model.TimeOnPageDeltaSeconds, model.IsCompletedOverride);

            bool success = await _progressService.UpdateVideoProgressAsync(
                user.Id,
                model.VideoId,
                model.LastWatchedPositionSeconds,
                model.TimeOnPageDeltaSeconds, // Bu artık "sayfada kalma süresi" deltası
                model.IsCompletedOverride
            );

            if (success)
            {
                return Ok(new { message = "İlerleme başarıyla güncellendi." });
            }
            return StatusCode(StatusCodes.Status500InternalServerError, new { message = "İlerleme güncellenirken bir sunucu hatası oluştu." });
        }

        [HttpGet("getvideoprogress")]
        public async Task<IActionResult> GetVideoProgress([FromQuery] int videoId)
        {
            if (videoId <= 0) return BadRequest(new { message = "Geçerli bir video ID'si belirtilmelidir." });
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized(new { message = "Kullanıcı bulunamadı." });

            var progressViewModel = await _progressService.GetVideoProgressAsync(user.Id, videoId);
            return Ok(progressViewModel);
        }
    }
}
