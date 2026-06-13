using CrytoExile.Backend.Data;
using CrytoExile.Backend.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CrytoExile.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ClientsController : ControllerBase
{
    private readonly AppDbContext _context;

    public ClientsController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<Client>>> GetClients()
    {
        return await _context.Clients.ToListAsync();
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<Client>> GetClient(int id)
    {
        var client = await _context.Clients.FindAsync(id);
        if (client == null)
        {
            return NotFound(new { message = "Cliente no encontrado" });
        }
        return client;
    }

    [HttpPost]
    public async Task<ActionResult<Client>> CreateClient(Client client)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var emailExists = await _context.Clients.AnyAsync(c => c.Email.ToLower() == client.Email.ToLower());
        if (emailExists)
        {
            return BadRequest(new { email = new[] { "Este correo electrónico ya está registrado" } });
        }

        _context.Clients.Add(client);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetClient), new { id = client.Id }, client);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateClient(int id, Client client)
    {
        if (id != client.Id)
        {
            return BadRequest(new { message = "El ID no coincide" });
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var emailExists = await _context.Clients.AnyAsync(c => c.Email.ToLower() == client.Email.ToLower() && c.Id != id);
        if (emailExists)
        {
            return BadRequest(new { email = new[] { "Este correo electrónico ya está en uso por otro cliente" } });
        }

        _context.Entry(client).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Clients.AnyAsync(c => c.Id == id))
            {
                return NotFound(new { message = "Cliente no encontrado" });
            }
            throw;
        }

        return NoContent();
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteClient(int id)
    {
        var client = await _context.Clients.FindAsync(id);
        if (client == null)
        {
            return NotFound(new { message = "Cliente no encontrado" });
        }

        _context.Clients.Remove(client);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    [HttpPost("login")]
    public async Task<ActionResult<Client>> Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Name))
        {
            return BadRequest(new { message = "El email y el nombre son obligatorios" });
        }

        var client = await _context.Clients.FirstOrDefaultAsync(c => 
            c.Email.ToLower() == request.Email.Trim().ToLower() && 
            c.Name.ToLower() == request.Name.Trim().ToLower());

        if (client == null)
        {
            return BadRequest(new { message = "No se encontró ningún miembro con ese Email y Nombre." });
        }

        return client;
    }

    [HttpPost("register")]
    public async Task<ActionResult<Client>> Register(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Phone))
        {
            return BadRequest(new { message = "Todos los campos (Nombre, Email, Teléfono) son obligatorios." });
        }

        try
        {
            var addr = new System.Net.Mail.MailAddress(request.Email);
            if (addr.Address != request.Email)
            {
                return BadRequest(new { message = "El formato de correo electrónico no es válido." });
            }
        }
        catch
        {
            return BadRequest(new { message = "El formato de correo electrónico no es válido." });
        }

        var emailExists = await _context.Clients.AnyAsync(c => c.Email.ToLower() == request.Email.Trim().ToLower());
        if (emailExists)
        {
            return BadRequest(new { message = "Este correo electrónico ya está registrado en el gremio." });
        }

        var client = new Client
        {
            Name = request.Name.Trim(),
            Email = request.Email.Trim(),
            Phone = request.Phone.Trim()
        };

        _context.Clients.Add(client);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetClient), new { id = client.Id }, client);
    }
}

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}

public class RegisterRequest
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
}
