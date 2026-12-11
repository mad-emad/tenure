using Tenure.Api.Common.Errors;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Hiring;
using Tenure.Api.Features.Hiring.Domain;

namespace Tenure.Api.Tests.Features.Hiring;

[Trait("Kind", "Unit")]
public sealed class HiringRulesTests
{
    private static readonly DateOnly Today = new(2027, 3, 15);
    private static readonly DateTimeOffset Now = new(2027, 3, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    [Trait("Req", "HIRE-03")]
    public void StageOf_derives_every_stage_in_priority_order()
    {
        Assert.Equal(
            CandidateStage.Hired,
            HiringRules.StageOf(
                Guid.NewGuid(),
                JobOfferStatus.Draft,
                Today.AddDays(-5),
                true,
                Today
            )
        );
        Assert.Equal(
            CandidateStage.OfferAccepted,
            HiringRules.StageOf(null, JobOfferStatus.Accepted, Today.AddDays(-5), true, Today)
        );
        Assert.Equal(
            CandidateStage.OfferDeclined,
            HiringRules.StageOf(null, JobOfferStatus.Rejected, Today.AddDays(5), true, Today)
        );
        Assert.Equal(
            CandidateStage.OfferExpired,
            HiringRules.StageOf(null, JobOfferStatus.Released, Today.AddDays(-1), true, Today)
        );
        Assert.Equal(
            CandidateStage.OfferReleased,
            HiringRules.StageOf(null, JobOfferStatus.Released, Today, false, Today)
        );
        Assert.Equal(
            CandidateStage.OfferInProgress,
            HiringRules.StageOf(null, JobOfferStatus.Draft, Today.AddDays(10), true, Today)
        );
        Assert.Equal(
            CandidateStage.Preboarding,
            HiringRules.StageOf(null, null, null, hasTasks: true, Today)
        );
        Assert.Equal(
            CandidateStage.NotStarted,
            HiringRules.StageOf(null, null, null, hasTasks: false, Today)
        );
    }

    [Fact]
    [Trait("Req", "HIRE-23")]
    public void JobOffer_release_requires_today_lte_validUntil_lte_joiningDate()
    {
        var pastValidity = new JobOffer(
            Guid.NewGuid(),
            "Engineer",
            Guid.NewGuid(),
            null,
            Today.AddDays(10),
            Today.AddDays(-1)
        );
        var pastError = Assert.Throws<InvalidRequestException>(() =>
            pastValidity.Release(Guid.NewGuid(), Now, Today)
        );
        Assert.Equal("validUntil", pastError.Field);

        var joinBeforeValidity = new JobOffer(
            Guid.NewGuid(),
            "Engineer",
            Guid.NewGuid(),
            null,
            Today.AddDays(2),
            Today.AddDays(5)
        );
        var joinError = Assert.Throws<InvalidRequestException>(() =>
            joinBeforeValidity.Release(Guid.NewGuid(), Now, Today)
        );
        Assert.Equal("joiningDate", joinError.Field);

        var valid = new JobOffer(
            Guid.NewGuid(),
            "Engineer",
            Guid.NewGuid(),
            null,
            Today.AddDays(5),
            Today
        );
        valid.Release(Guid.NewGuid(), Now, Today);
        Assert.Equal(JobOfferStatus.Released, valid.Status);
    }

    [Fact]
    [Trait("Req", "HIRE-24")]
    [Trait("Req", "HIRE-25")]
    public void JobOffer_answer_rejects_draft_expired_and_second_answer()
    {
        var offer = new JobOffer(
            Guid.NewGuid(),
            "Engineer",
            Guid.NewGuid(),
            null,
            Today.AddDays(10),
            Today.AddDays(2)
        );
        var draftConflict = Assert.Throws<DomainException>(() =>
            offer.RecordAnswer(true, Guid.NewGuid(), Now, Today, null)
        );
        Assert.Equal(CommonErrors.StateChanged, draftConflict.Error);

        offer.Release(Guid.NewGuid(), Now, Today);
        var expiredConflict = Assert.Throws<DomainException>(() =>
            offer.RecordAnswer(true, Guid.NewGuid(), Now, Today.AddDays(3), null)
        );
        Assert.Equal(CommonErrors.StateChanged, expiredConflict.Error);
        Assert.Equal("expired", expiredConflict.Extensions["currentStatus"]);

        offer.RecordAnswer(false, Guid.NewGuid(), Now, Today.AddDays(2), "Took another role");
        Assert.Equal(JobOfferStatus.Rejected, offer.Status);
        Assert.Equal("Took another role", offer.ResponseNote);

        var secondAttempt = Assert.Throws<DomainException>(() =>
            offer.RecordAnswer(true, Guid.NewGuid(), Now, Today.AddDays(2), null)
        );
        Assert.Equal(CommonErrors.StateChanged, secondAttempt.Error);
    }

    [Fact]
    [Trait("Req", "HIRE-20")]
    public void JobOffer_SetPay_checks_money_bounds_and_two_decimals()
    {
        var offer = new JobOffer(
            Guid.NewGuid(),
            "Engineer",
            Guid.NewGuid(),
            null,
            Today.AddDays(10),
            Today.AddDays(5)
        );
        Assert.Throws<InvalidRequestException>(() => offer.SetPay(-1m, PaymentMethod.BankTransfer));
        Assert.Throws<InvalidRequestException>(() =>
            offer.SetPay(5000.123m, PaymentMethod.BankTransfer)
        );
        offer.SetPay(5000.50m, PaymentMethod.Cash);
        Assert.Equal(5000.50m, offer.BasicSalary);
        Assert.Equal(PaymentMethod.Cash, offer.PaymentMethod);
    }

    [Fact]
    [Trait("Req", "HIRE-10")]
    [Trait("Req", "HIRE-12")]
    public void CandidateTask_validates_dates_and_feedback_requirements()
    {
        Assert.Throws<InvalidRequestException>(() =>
            new CandidateTask(Guid.NewGuid(), "Screen", "", Today, Today.AddDays(-1), null)
        );

        var task = new CandidateTask(Guid.NewGuid(), "Screen", "", Today, Today.AddDays(2), null);
        Assert.Throws<InvalidRequestException>(() =>
            task.RecordFeedback(CandidateTaskStatus.Passed, "")
        );
        Assert.Throws<InvalidRequestException>(() =>
            task.RecordFeedback(CandidateTaskStatus.Failed, "   ")
        );

        task.RecordFeedback(CandidateTaskStatus.Passed, "Strong interview.");
        Assert.Equal(CandidateTaskStatus.Passed, task.Status);
        task.RecordFeedback(CandidateTaskStatus.InProgress, "");
        Assert.Equal(CandidateTaskStatus.InProgress, task.Status);
    }

    [Fact]
    [Trait("Req", "HIRE-05")]
    public void Hired_candidate_refuses_changes_with_hired_status()
    {
        var candidate = new Candidate("A", "a@example.com", "", "Dev", null);
        candidate.MarkHired(Guid.NewGuid());
        var error = Assert.Throws<DomainException>(() => candidate.EnsureNotHired());
        Assert.Equal(CommonErrors.StateChanged, error.Error);
        Assert.Equal(CandidateStage.Hired, error.Extensions["currentStatus"]);
    }
}
