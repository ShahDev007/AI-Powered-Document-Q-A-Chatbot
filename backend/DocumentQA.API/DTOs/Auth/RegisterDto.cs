using System.ComponentModel.DataAnnotations;

namespace DocumentQA.API.DTOs.Auth;

public record RegisterDto(
    [Required, MinLength(3), MaxLength(50)] string Username,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password
);
