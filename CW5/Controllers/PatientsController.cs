using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CW5.Data;
using CW5.DTOs;
using CW5.Models;
 
namespace CW5.Controllers;
 
[ApiController]
[Route("api/[controller]")]
public class PatientsController : ControllerBase
{
    private readonly HospitalContext _context;
 
    public PatientsController(HospitalContext context)
    {
        _context = context;
    }
    [HttpGet]
    public async Task<IActionResult> GetPatients([FromQuery] string? search)
    {
        var query = _context.Patients.AsQueryable();
 
        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(p =>
                EF.Functions.Like(p.FirstName, $"%{search}%") ||
                EF.Functions.Like(p.LastName, $"%{search}%")
            );
        }
 
        var result = await query
            .Select(p => new PatientDto
            {
                Pesel = p.Pesel,
                FirstName = p.FirstName,
                LastName = p.LastName,
                Age = p.Age,
                Sex = p.Sex
            })
            .ToListAsync();
 
        return Ok(result);
    }
    [HttpPost("{pesel}/bedassignments")]
    public async Task<IActionResult> CreateBedAssignment(
        string pesel,
        [FromBody] CreateBedAssignmentRequest request)
    {
        var patient = await _context.Patients.FindAsync(pesel);
        if (patient == null)
        {
            return NotFound($"Pacjent o PESEL '{pesel}' nie został znaleziony.");
        }
        var ward = await _context.Wards.FindAsync(request.WardId);
        if (ward == null)
        {
            return NotFound($"Oddział o Id '{request.WardId}' nie został znaleziony.");
        }
        var bedType = await _context.BedTypes.FindAsync(request.BedTypeId);
        if (bedType == null)
        {
            return NotFound($"Typ łóżka o Id '{request.BedTypeId}' nie został znaleziony.");
        }
        var requestFrom = request.From;
        var requestTo = request.To;
 
        var availableBed = await _context.Beds
            .Where(b => b.BedTypeId == request.BedTypeId)
            .Where(b => b.Room.WardId == request.WardId)
            .Where(b => !b.BedAssignments.Any(ba =>
                (requestTo == null || ba.From < requestTo) &&
                (ba.To == null || ba.To > requestFrom)
            ))
            .FirstOrDefaultAsync();
 
        if (availableBed == null)
        {
            return NotFound(
                $"Brak wolnego łóżka typu '{bedType.Name}' " +
                $"w oddziale '{ward.Name}' " +
                $"w podanym okresie czasu.");
        }
        var bedAssignment = new BedAssignment
        {
            PatientPesel = pesel,
            BedId = availableBed.Id,
            From = request.From,
            To = request.To
        };
 
        _context.BedAssignments.Add(bedAssignment);
        await _context.SaveChangesAsync();
 
        return CreatedAtAction(nameof(GetPatients), new { }, new
        {
            bedAssignment.Id,
            bedAssignment.PatientPesel,
            bedAssignment.BedId,
            bedAssignment.From,
            bedAssignment.To
        });
    }
}