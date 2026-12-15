using ApsSettings.Data;
using ApsSettings.Data.Models;
using Bulk_Uploader_Electron.Utils;
using Hangfire.Storage.SQLite.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Reflection;
using Ac.Net.Authentication;
using Serilog;

namespace Bulk_Uploader_Electron.Controllers;

public class SettingsController: ControllerBase
{
    private readonly DataContext _dataContext;

    public SettingsController(DataContext dataContext)
    {
        _dataContext = dataContext;
    }

    [HttpGet]
    [Route("api/settings")]
    public async Task<ActionResult> GetSettings()
    {
        var settings = await _dataContext.Settings.ToListAsync();
        return Ok(settings);
    }

    [HttpPatch]
    [Route("api/settings")]
    public async Task<ActionResult> PatchSettings([FromBody] List<Setting> settings )
    {
        _dataContext.Settings.UpdateRange(settings);
        await _dataContext.SaveChangesAsync();
        
        var props = typeof(AppSettings).GetProperties().ToDictionary(x => x.Name, x => x);
        foreach (var item in settings)
        {
            if (props.ContainsKey(item.Key))
            {
                props[item.Key].SetValue(AppSettings.Instance, item.Value);
            }
        }
        return Ok();
    }

    [HttpPost]
    [Route("api/settings/batch")]
    public async Task<ActionResult> BatchPostSettings([FromBody] List<Setting> settings)
    {
        var posts = settings.Where(p => p.SettingId == 0);
        var patch = settings.Where(p => p.SettingId > 0);
        _dataContext.Settings.UpdateRange(patch);
        await _dataContext.Settings.AddRangeAsync(patch);
        await _dataContext.SaveChangesAsync();
        UpdateUsedApsCredentials();
        return Ok();
    }

    [HttpPost]
    [Route("api/settings")]
    public async Task<ActionResult> PostSettings([FromBody] List<Setting> settings )
    {
        await _dataContext.Settings.AddRangeAsync(settings);
        await _dataContext.SaveChangesAsync();
        
        var props = typeof(AppSettings).GetProperties().ToDictionary(x => x.Name, x => x);
        foreach (var item in settings)
        {
            if (props.ContainsKey(item.Key))
            {
                props[item.Key].SetValue(AppSettings.Instance, item.Value);
            }
        }
        return Created("api/settings", settings);
    }

    [HttpDelete]
    [Route("api/settings")]
    public async Task<ActionResult> DeleteSettings([FromBody] List<Setting> settings )
    {
        _dataContext.Settings.RemoveRange(settings);
        await _dataContext.SaveChangesAsync();
        return Ok();
    }

    public async void UpdateUsedApsCredentials()
    {
        var clientIdSetting = await _dataContext.Settings.Where(x => x.Key == "ClientId").FirstOrDefaultAsync();
        var clientSecretSetting = await _dataContext.Settings.Where(x => x.Key == "ClientSecret").FirstOrDefaultAsync();

        if (!string.IsNullOrEmpty(clientIdSetting?.Value) && !string.IsNullOrEmpty(clientSecretSetting?.Value))
        {
            AppSettings.Instance.ClientId = clientIdSetting.Value;
            AppSettings.Instance.ClientSecret = clientSecretSetting.Value;
        }
    }

    
    [HttpGet]
    [Route("api/settings/threeLegged/check")]
    public async Task<ActionResult> CheckThreeLegged()
    {
        return Ok(ThreeLeggedTokenManager.Instance.IsAuthenticated);
    }
    
    [HttpGet]
    [Route("api/settings/threeLegged/getAuthUrl")]
    public ActionResult GetAuthUrl()
    {
        try
        {
            var url = ThreeLeggedTokenManager.Instance.AuthUrl();
            Log.Information("3-legged authorize URL: {AuthUrl}", url);
            return Ok(url);
        }
        catch (Exception e)
        {
            Log.Error(e, "Failed to build 3-legged authorize URL");
            return StatusCode(500, new { message = e.Message });
        }
    }

    /// <summary>Plain-text authorize URL for debugging (copy from browser while the app is running).</summary>
    [HttpGet]
    [Route("api/settings/threeLegged/authUrlText")]
    public ActionResult GetAuthUrlText()
    {
        try
        {
            var url = ThreeLeggedTokenManager.Instance.AuthUrl();
            return Content(url, "text/plain");
        }
        catch (Exception e)
        {
            return Content($"ERROR: {e.Message}", "text/plain");
        }
    }
    
    [HttpPost]
    [Route("api/settings/threeLegged")]
    public async Task<ActionResult> UpdateThreeLegged([FromBody] CodeDTU code)
    {
        await ThreeLeggedTokenManager.Instance.GetTokenFromRequestCode(code.Code);
        return Ok();
    }
    
    [HttpDelete]
    [Route("api/settings/threeLegged")]
    public async Task<ActionResult> ClearThreeLegged()
    {
        ThreeLeggedTokenManager.Instance.Logout();
        return Ok();
    }

    [HttpGet]
    [Route("/code")]
    public async Task<IActionResult> Code([FromQuery] string? code, [FromQuery] string? error, [FromQuery] string? error_description)
    {
        if (!string.IsNullOrEmpty(error))
        {
            Log.Warning("APS OAuth redirect error: {Error} — {Description}", error, error_description);
            return Content(
                $"<html><body style='font-family:sans-serif;padding:1rem'><h2>Sign-in failed</h2><p><b>{System.Net.WebUtility.HtmlEncode(error)}</b></p><p>{System.Net.WebUtility.HtmlEncode(error_description ?? "")}</p><p>Check APS app callback <code>http://localhost:8083/code</code> and API access for 3-legged scopes.</p></body></html>",
                "text/html");
        }

        try
        {
            await ThreeLeggedTokenManager.Instance.GetTokenFromRequestCode(code);
            return Content("<html><body>Signed in. You can close this window.<script>window.close()</script></body></html>", "text/html");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "3-legged token exchange failed for /code callback");
            return Content(
                $"<html><body style='font-family:sans-serif;padding:1rem'><h2>Token exchange failed</h2><pre>{System.Net.WebUtility.HtmlEncode(ex.Message)}</pre></body></html>",
                "text/html");
        }
    }
    
}

public class CodeDTU
{
    public string Code { get; set; }
}