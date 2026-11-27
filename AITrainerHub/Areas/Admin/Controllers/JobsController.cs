using AITrainerHub.Extensions;
using AITrainerHub.Presentation;
using AITrainerHub.Request_Models.Jobs;
using AITrainerHub.ViewModels;
using AITrainersHub.Application.Features.Categories.Queries;
using AITrainersHub.Application.Features.Jobs.Commands;
using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Features.Jobs.Queries;
using AITrainersHub.Application.Features.Platform.Queries;
using AITrainersHub.Application.Interfaces;
using FluentValidation;
using huzcodes.Extensions.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AITrainerHub.Area.Admin.Controllers
{
    /// <summary>
    /// Administrators can review every job, manually create and edit jobs,
    /// change their active state, delete stale records, and trigger job-board
    /// synchronization.
    /// </summary>
    public class JobsController : AdminBaseController
    {
        private const int PageSize = 20;

        private readonly IMediator _mediator;
        private readonly IPlatformJobSyncService _platformJobSyncService;

        public JobsController(
            IMediator mediator,
            IPlatformJobSyncService platformJobSyncService)
        {
            _mediator = mediator;
            _platformJobSyncService = platformJobSyncService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? search,
            Guid? platformId,
            Guid? categoryId,
            bool? isActive,
            string? sourceProvider,
            int page = 1,
            CancellationToken cancellationToken = default)
        {
            search = NormalizeOptional(search);
            sourceProvider = NormalizeOptional(sourceProvider);

            var jobs = await _mediator.Send(
                new ReadAdminJobsQuery(
                    platformId,
                    categoryId,
                    isActive,
                    sourceProvider,
                    search),
                cancellationToken);

            if (page < 1)
            {
                page = 1;
            }

            var totalPages = jobs.Count == 0
                ? 1
                : (int)Math.Ceiling(jobs.Count / (double)PageSize);

            if (page > totalPages)
            {
                page = totalPages;
            }

            var platforms = await _mediator.Send(new ReadPlatformsQuery(), cancellationToken);
            var categories = await _mediator.Send(new ReadCategoriesQuery(), cancellationToken);

            ViewData["Title"] = "Manage Jobs";

            return View(new AdminJobsIndexViewModel
            {
                Jobs = jobs
                    .Skip((page - 1) * PageSize)
                    .Take(PageSize)
                    .ToList(),
                SearchTerm = search,
                PlatformId = platformId,
                CategoryId = categoryId,
                IsActive = isActive,
                SourceProvider = sourceProvider,
                Platforms = platforms.OrderBy(platform => platform.Name).ToList(),
                Categories = categories.OrderBy(category => category.Name).ToList(),
                Page = page,
                PageSize = PageSize,
                TotalCount = jobs.Count
            });
        }

        [HttpGet]
        public async Task<IActionResult> Create(CancellationToken cancellationToken)
        {
            var model = await BuildFormViewModelAsync(
                new JobFormRequest
                {
                    IsActive = true,
                    PostedAt = DateTime.UtcNow
                },
                null,
                cancellationToken);

            ViewData["Title"] = "Add Job";
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind(Prefix = "Form")] JobFormRequest form,
            CancellationToken cancellationToken)
        {
            ViewData["Title"] = "Add Job";

            if (!ModelState.IsValid)
            {
                var invalidModel = await BuildFormViewModelAsync(form, null, cancellationToken);
                return View(invalidModel);
            }

            try
            {
                var command = new AddJobCommand
                {
                    PlatformId = form.PlatformId!.Value,
                    CategoryId = form.CategoryId!.Value,
                    TitleEn = form.TitleEn.Trim(),
                    TitleAr = NormalizeOptional(form.TitleAr),
                    SummaryEn = NormalizeOptional(form.SummaryEn),
                    SummaryAr = NormalizeOptional(form.SummaryAr),
                    DescriptionEn = form.DescriptionEn.Trim(),
                    DescriptionAr = NormalizeOptional(form.DescriptionAr),
                    Location = form.Location.Trim(),
                    ApplyUrl = form.ApplyUrl.Trim(),
                    PayRange = NormalizeOptional(form.PayRange),
                    MaxHourlyRate = form.MaxHourlyRate,
                    RequiredSkills = NormalizeOptional(form.RequiredSkills),
                    SupportedLanguages = NormalizeOptional(form.SupportedLanguages),
                    RequiresExperience = form.RequiresExperience,
                    PostedAt = AsUtc(form.PostedAt),
                    ExternalJobId = NormalizeOptional(form.ExternalJobId),
                    SourceProvider = NormalizeOptional(form.SourceProvider)
                };

                await _mediator.Send(command, cancellationToken);

                TempData["Success"] = "Job created successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (ValidationException exception)
            {
                ModelState.AddValidationErrors(exception);
                var invalidModel = await BuildFormViewModelAsync(form, null, cancellationToken);
                return View(invalidModel);
            }
            catch (ResultException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id, CancellationToken cancellationToken)
        {
            AdminJobDto job;

            try
            {
                job = await _mediator.Send(new ReadAdminJobByIdQuery(id), cancellationToken);
            }
            catch (ResultException)
            {
                TempData["Error"] = "Job not found.";
                return RedirectToAction(nameof(Index));
            }

            var form = new JobFormRequest
            {
                Id = job.Id,
                PlatformId = job.PlatformId,
                CategoryId = job.CategoryId,
                TitleEn = job.TitleEn,
                TitleAr = job.TitleAr,
                SummaryEn = job.SummaryEn,
                SummaryAr = job.SummaryAr,
                DescriptionEn = job.DescriptionEn,
                DescriptionAr = job.DescriptionAr,
                Location = job.Location,
                ApplyUrl = job.ApplyUrl,
                PayRange = job.PayRange,
                MaxHourlyRate = job.MaxHourlyRate,
                RequiredSkills = job.RequiredSkills,
                SupportedLanguages = job.SupportedLanguages,
                RequiresExperience = job.RequiresExperience,
                PostedAt = job.PostedAt,
                IsActive = job.IsActive,
                ExternalJobId = job.ExternalJobId,
                SourceProvider = job.SourceProvider
            };

            var model = await BuildFormViewModelAsync(
                form,
                job.PlatformName,
                cancellationToken,
                job.LastSyncedAt);

            ViewData["Title"] = "Edit Job";
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            Guid id,
            [Bind(Prefix = "Form")] JobFormRequest form,
            CancellationToken cancellationToken)
        {
            if (form.Id != Guid.Empty && form.Id != id)
            {
                return BadRequest();
            }

            form.Id = id;
            ViewData["Title"] = "Edit Job";

            if (!ModelState.IsValid)
            {
                var invalidModel = await BuildFormViewModelAsync(form, null, cancellationToken);
                return View(invalidModel);
            }

            try
            {
                var command = new UpdateJobCommand
                {
                    Id = id,
                    PlatformId = form.PlatformId!.Value,
                    CategoryId = form.CategoryId!.Value,
                    TitleEn = form.TitleEn.Trim(),
                    TitleAr = NormalizeOptional(form.TitleAr) ?? string.Empty,
                    SummaryEn = NormalizeOptional(form.SummaryEn) ?? string.Empty,
                    SummaryAr = NormalizeOptional(form.SummaryAr) ?? string.Empty,
                    DescriptionEn = form.DescriptionEn.Trim(),
                    DescriptionAr = NormalizeOptional(form.DescriptionAr) ?? string.Empty,
                    Location = form.Location.Trim(),
                    ApplyUrl = form.ApplyUrl.Trim(),
                    PayRange = NormalizeOptional(form.PayRange) ?? string.Empty,
                    MaxHourlyRate = form.MaxHourlyRate ?? 0m,
                    RequiredSkills = NormalizeOptional(form.RequiredSkills) ?? string.Empty,
                    SupportedLanguages = NormalizeOptional(form.SupportedLanguages) ?? string.Empty,
                    RequiresExperience = form.RequiresExperience,
                    PostedAt = AsUtc(form.PostedAt),
                    ExternalJobId = NormalizeOptional(form.ExternalJobId) ?? string.Empty,
                    SourceProvider = NormalizeOptional(form.SourceProvider) ?? string.Empty,
                    IsActive = form.IsActive
                };

                await _mediator.Send(command, cancellationToken);

                TempData["Success"] = "Job updated successfully.";
                return RedirectToAction(nameof(Edit), new { id });
            }
            catch (ValidationException exception)
            {
                ModelState.AddValidationErrors(exception);
                var invalidModel = await BuildFormViewModelAsync(form, null, cancellationToken);
                return View(invalidModel);
            }
            catch (ResultException exception)
            {
                TempData["Error"] = exception.Message;
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(
            Guid id,
            string? returnUrl,
            CancellationToken cancellationToken)
        {
            try
            {
                var isActive = await _mediator.Send(
                    new ToggleJobActiveStatusCommand(id),
                    cancellationToken);

                TempData["Success"] = isActive
                    ? "Job activated successfully."
                    : "Job deactivated successfully.";
            }
            catch (ResultException exception)
            {
                TempData["Error"] = exception.Message;
            }

            return RedirectBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(
            Guid id,
            string? returnUrl,
            CancellationToken cancellationToken)
        {
            try
            {
                await _mediator.Send(new DeleteJobCommand(id), cancellationToken);
                TempData["Success"] = "Job deleted successfully.";
            }
            catch (ResultException exception)
            {
                TempData["Error"] = exception.Message;
            }

            return RedirectBack(returnUrl);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SyncAll(
            string? returnUrl,
            CancellationToken cancellationToken)
        {
            try
            {
                await _platformJobSyncService.SyncAllConfiguredPlatformsAsync(cancellationToken);
                TempData["Success"] =
                    "Job synchronization finished for every configured platform. Check the platform pages for per-platform counts.";
            }
            catch (Exception exception)
            {
                TempData["Error"] = $"Job synchronization failed: {exception.Message}";
            }

            return RedirectBack(returnUrl);
        }

        private async Task<AdminJobFormViewModel> BuildFormViewModelAsync(
            JobFormRequest form,
            string? existingPlatformName,
            CancellationToken cancellationToken,
            DateTime? lastSyncedAt = null)
        {
            var platforms = await _mediator.Send(new ReadPlatformsQuery(), cancellationToken);
            var categories = await _mediator.Send(new ReadCategoriesQuery(), cancellationToken);

            if (!form.PlatformId.HasValue && form.Id == Guid.Empty && platforms.Count > 0)
            {
                form.PlatformId = platforms[0].Id;
            }

            return new AdminJobFormViewModel
            {
                Form = form,
                Platforms = platforms.OrderBy(platform => platform.Name).ToList(),
                Categories = categories.OrderBy(category => category.Name).ToList(),
                ExistingPlatformName = existingPlatformName,
                LastSyncedAt = lastSyncedAt
            };
        }

        private IActionResult RedirectBack(string? returnUrl)
        {
            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        private static DateTime? AsUtc(DateTime? value)
        {
            if (!value.HasValue)
            {
                return null;
            }

            return value.Value.Kind switch
            {
                DateTimeKind.Utc => value.Value,
                DateTimeKind.Local => value.Value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value.Value, DateTimeKind.Utc)
            };
        }

        private static string? NormalizeOptional(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
