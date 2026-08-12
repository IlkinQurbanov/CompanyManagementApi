namespace CompanyManagement.Domain.Exceptions;

/// <summary>
/// Biznes qaydası pozulduqda atılan exception-ların baza sinfi.
/// Middleware bu iyerarxiyaya baxaraq HTTP status kodu seçir.
/// </summary>
public abstract class AppException : Exception
{
    protected AppException(string message) : base(message) { }
}

/// <summary>400 - daxil edilən məlumat biznes qaydasına uyğun deyil.</summary>
public class ValidationException : AppException
{
    public ValidationException(string message) : base(message) { }
}

/// <summary>401 - autentifikasiya uğursuzdur.</summary>
public class AuthException : AppException
{
    public AuthException(string message) : base(message) { }
}

/// <summary>403 - istifadəçi tanınır, lakin bu resursa icazəsi yoxdur.</summary>
public class ForbiddenException : AppException
{
    public ForbiddenException(string message) : base(message) { }
}

/// <summary>404 - resurs tapılmadı.</summary>
public class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message) { }
}

/// <summary>409 - resursun mövcud vəziyyəti ilə ziddiyyət (təkrar ödəniş, təkrar email).</summary>
public class ConflictException : AppException
{
    public ConflictException(string message) : base(message) { }
}
