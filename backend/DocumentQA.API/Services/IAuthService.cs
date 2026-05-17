using DocumentQA.API.DTOs.Auth;

namespace DocumentQA.API.Services;

public interface IAuthService
{
    Task<TokenDto> RegisterAsync(RegisterDto dto);
    Task<TokenDto> LoginAsync(LoginDto dto);
}
