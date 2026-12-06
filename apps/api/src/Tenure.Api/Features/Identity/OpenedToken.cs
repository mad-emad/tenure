using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Identity;

/// <summary>A token that passed every check of SEC-24, with its account and person, tracked.</summary>
public sealed record OpenedToken(AccountToken Token, Account Account, Employee Employee);
