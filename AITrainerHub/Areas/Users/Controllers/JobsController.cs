using AITrainerHub.Presentation;
using AITrainerHub.Services;
using AITrainerHub.ViewModels;
using AITrainersHub.Application.Features.Analytics.Commands;
using AITrainersHub.Application.Features.Jobs.DTOs;
using AITrainersHub.Application.Features.Jobs.Queries;
using huzcodes.Extensions.Exceptions;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace AITrainerHub.Areas.Users.Controllers
{
    [Area("Users")]
    public class JobsController : Controller
    {
        private readonly IMediator _mediator;

        public JobsController(IMediator mediator)
        {
            _mediator = mediator;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            string? searchTerm,
            Guid? platformId,
            List<Guid>? categoryIds,
            bool? requiresExperience,
            string? language,
            decimal? minHourlyRate,
            JobSortBy sortBy = JobSortBy.Newest,
            int pageNumber = 1,
            int pageSize = ReadPublicJobsQuery.DefaultPageSize,
            CancellationToken cancellationToken = default)
        {
            var normalizedCategories = categoryIds?
                .Where(id => id != Guid.Empty)
                .Distinct()
                .ToList() ?? new List<Guid>();

            searchTerm = NormalizeOptional(searchTerm);
            language = NormalizeOptional(language);

            if (minHourlyRate.HasValue && minHourlyRate.Value < 0)
            {
                minHourlyRate = null;
            }

            if (pageNumber < 1)
            {
                pageNumber = 1;
            }

            if (pageSize < 1)
            {
                pageSize = ReadPublicJobsQuery.DefaultPageSize;
            }
            else if (pageSize > 48)
            {
                pageSize = 48;
            }

            var query = new ReadPublicJobsQuery(
                searchTerm,
                platformId,
                normalizedCategories.Count == 0 ? null : normalizedCategories,
                requiresExperience,
                language,
                minHourlyRate,
                sortBy,
                pageNumber,
                pageSize);

            var results = await _mediator.Send(query, cancellationToken);

            if (results.TotalPages > 0 && pageNumber > results.TotalPages)
            {
                query.PageNumber = results.TotalPages;
                pageNumber = results.TotalPages;
                results = await _mediator.Send(query, cancellationToken);
            }

            ViewData["Title"] = "AI Training Jobs Board";

            return View(new PublicJobsIndexViewModel
            {
                Results = results,
                SearchTerm = searchTerm,
                PlatformId = platformId,
                CategoryIds = normalizedCategories,
                RequiresExperience = requiresExperience,
                Language = language,
                MinHourlyRate = minHourlyRate,
                SortBy = sortBy,
                PageNumber = pageNumber,
                PageSize = pageSize
            });
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id, CancellationToken cancellationToken)
        {
            JobDetailsDto job;

            try
            {
                job = await _mediator.Send(new ReadJobByIdQuery(id), cancellationToken);
            }
            catch (ResultException)
            {
                TempData["Error"] = "This job is no longer available.";
                return RedirectToAction(nameof(Index));
            }

            var visitorHash = VisitorHashService.GetOrCreateVisitorHash(HttpContext);

            try
            {
                await _mediator.Send(
                    new RecordJobViewCommand(id, visitorHash),
                    cancellationToken);
            }
            catch
            {
                // Job view analytics must never prevent the details page rendering.
            }

            ViewData["Title"] = string.IsNullOrWhiteSpace(job.TitleEn)
                ? "Job details"
                : job.TitleEn;

            return View(job);
        }

        [HttpGet]
        public async Task<IActionResult> Apply(Guid id, CancellationToken cancellationToken)
        {
            var visitorHash = VisitorHashService.GetOrCreateVisitorHash(HttpContext);
            string? applyUrl = null;

            try
            {
                applyUrl = await _mediator.Send(
                    new RecordJobApplyClickCommand(id, visitorHash),
                    cancellationToken);
            }
            catch
            {
                // Fall through to the job details page when tracking fails.
            }

            if (!string.IsNullOrWhiteSpace(applyUrl) &&
                Uri.TryCreate(applyUrl, UriKind.Absolute, out var destination) &&
                (destination.Scheme == Uri.UriSchemeHttp || destination.Scheme == Uri.UriSchemeHttps))
            {
                return Redirect(applyUrl);
            }

            TempData["Error"] = "This job is no longer accepting applications.";
            return RedirectToAction(nameof(Details), new { id });
        }

        private static string? NormalizeOptional(string? value)
            => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
