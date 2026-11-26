using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Security;
using DTOs;
using UserInterfaces;

namespace Controllers;

[ApiController]
[Route("api/[controller]")]
public class UsersController : ControllerBase
{
    private readonly IUserService _userService;
    private readonly IJwtTokenService _jwtTokenService;
    public UsersController(IUserService userService, IJwtTokenService jwtTokenService)
    {
        _userService = userService;
        _jwtTokenService = jwtTokenService;
    }

    [AllowAnonymous] // anyone can create an account
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        [FromBody] RegisterUser request)
    {
        var user = await _userService.RegisterAsync(request);

        if (user == null)
        {
            return BadRequest(new
            {
                message = "Email or username already exists."
            });
        }

        return StatusCode(201, new
        {
            message = "User registered successfully.",
            user.id,
            user.first_name,
            user.last_name,
            user.email,
            user.username
        });
    }
    [AllowAnonymous] // this is where a user signs in
    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginUser loginUser)
    {
        var user = await _userService.Login(loginUser);
        if (user == null)
        {
            return BadRequest(new
            {
                message = "Invalid username or password."
            });
        }
        var token = _jwtTokenService.CreateToken(user);

        return Ok(new
        {
            message = "Login successful.",
            token = token.Token,
            expires_at = token.ExpiresAtUtc,
            user = new
            {
                user.id,
                user.first_name,
                user.last_name,
                user.email,
                user.username
            }
        });
    }
}