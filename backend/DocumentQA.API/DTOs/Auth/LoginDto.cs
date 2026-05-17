using System.ComponentModel.DataAnnotations;

namespace DocumentQA.API.DTOs.Auth;

public record LoginDto(
    [Required, EmailAddress] string Email,
    [Required] string Password
);
