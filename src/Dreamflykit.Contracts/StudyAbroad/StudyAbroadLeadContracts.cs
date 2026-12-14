namespace Dreamflykit.Contracts.StudyAbroad;

public sealed class EducationLoanApplicationLeadDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string TargetCountry { get; set; } = string.Empty;
    public string DesiredLoanAmount { get; set; } = string.Empty;
    public string CourseOrProgram { get; set; } = string.Empty;
    public string CollateralType { get; set; } = "Non-Collateral";
    public string Notes { get; set; } = string.Empty;
}

public sealed class ConsultancyLeadDto
{
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string TargetDegree { get; set; } = string.Empty;
    public string DestinationCountry { get; set; } = string.Empty;
    public string InterestedProgram { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
}
