using Clinique.RendezVousService.Models;
using Clinique.RendezVousService.Services;
using Microsoft.AspNetCore.Mvc;

namespace Clinique.RendezVousService.Controllers;

[ApiController]
[Route("rendezvous")]
public sealed class RendezVousController(RendezVousManager service) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<RendezVous>> Create(
        CreateRendezVousRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var created = await service.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
        }
        catch (RessourceIntrouvableException e)
        {
            return NotFound(new { message = e.Message });
        }
        catch (ConflitException e)
        {
            return Conflict(new { message = e.Message });
        }
        catch (ServiceIndisponibleException e)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = e.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<RendezVous>> GetById(string id, CancellationToken cancellationToken)
    {
        var rendezVous = await service.FindByIdAsync(id, cancellationToken);
        return rendezVous is null ? NotFound() : rendezVous;
    }

    [HttpGet]
    public async Task<ActionResult<List<RendezVous>>> Search(
        [FromQuery] long? patientId,
        [FromQuery] long? medecinId,
        [FromQuery] DateOnly? date,
        CancellationToken cancellationToken)
    {
        if (patientId is null && medecinId is null)
        {
            return BadRequest(new { message = "Préciser patientId ou medecinId" });
        }
        return await service.FindAsync(patientId, medecinId, date, cancellationToken);
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<RendezVous>> Reschedule(
        string id, UpdateRendezVousRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return await service.RescheduleAsync(id, request.CreneauId!.Value, cancellationToken);
        }
        catch (RessourceIntrouvableException e)
        {
            return NotFound(new { message = e.Message });
        }
        catch (ConflitException e)
        {
            return Conflict(new { message = e.Message });
        }
        catch (ServiceIndisponibleException e)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = e.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Cancel(string id, CancellationToken cancellationToken)
    {
        try
        {
            await service.CancelAsync(id, cancellationToken);
            return NoContent();
        }
        catch (RessourceIntrouvableException e)
        {
            return NotFound(new { message = e.Message });
        }
        catch (ConflitException e)
        {
            return Conflict(new { message = e.Message });
        }
        catch (ServiceIndisponibleException e)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { message = e.Message });
        }
    }
}
