// Mirrors Core/Modules/Requests/Auth/UserAuthRequest.cs

export interface LoginRequestDto {
  email: string
  password: string
}

export interface RegisterRequestDto extends LoginRequestDto {
  fullName: string
}

// Errors from controllers: BadRequest(new { error = "..." })
export interface ApiErrorDto {
  error?: string
  title?: string // ASP.NET validation problem details
}