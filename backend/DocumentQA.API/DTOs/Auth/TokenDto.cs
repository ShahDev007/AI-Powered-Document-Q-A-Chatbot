namespace DocumentQA.API.DTOs.Auth;

public record TokenDto(
    string Token,
    string Username,
    string Email,
    Guid UserId
);
