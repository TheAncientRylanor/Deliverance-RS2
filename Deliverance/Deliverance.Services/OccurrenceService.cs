using Deliverance.Model.Exceptions;
using Deliverance.Model.Request;
using Deliverance.Model.Responses;
using Deliverance.Model.SearchObjects;
using Deliverance.Services.Database;
using Deliverance.Services.Validators;
using FluentValidation;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Deliverance.Services
{
    public class OccurrenceService
        : BaseCRUDService<Occurrence, OccurrenceResponse, OccurrenceSearchObject, OccurrenceInsertRequest, OccurrenceUpdateRequest>,
            IOccurrenceService
    {
        private const string CacheKeyPrefix = "occurrences:";
        private static int _cacheVersion;
        private readonly IMemoryCache _cache;

        public OccurrenceService(IMapper mapper, DeliveranceDbContext dbContext, IMemoryCache cache,
            IValidator<OccurrenceInsertRequest> insertValidator, IValidator<OccurrenceUpdateRequest> updateValidator)
            : base(dbContext, mapper, insertValidator, updateValidator)
        {
            _cache = cache;
        }

        public override async Task<PageResult<OccurrenceResponse>> GetAllAsync(OccurrenceSearchObject? search = null,
            Guid userId = default, bool isAdmin = false)
        {
            if (search?.IncludeRetired == true && !isAdmin)
            {
                throw new ForbiddenException("Only admins can see retired questions.");
            }
            if (!string.IsNullOrWhiteSpace(search?.Question) || search?.IncludeRetired == true)
            {
                return await base.GetAllAsync(search, userId, isAdmin);
            }

            var key = $"{CacheKeyPrefix}{Volatile.Read(ref _cacheVersion)}:{search?.Page}:{search?.PageSize}:" +
                $"{search?.SortBy}:{search?.Descending}:{search?.IncludeTotalCount}";
            return (await _cache.GetOrCreateAsync(key, entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
                return base.GetAllAsync(search, userId, isAdmin);
            }))!;
        }

        protected override IQueryable<Occurrence> ApplyFilters(IQueryable<Occurrence> query, OccurrenceSearchObject? search, Guid userId = default, bool isAdmin = false)
        {
            if (search?.IncludeRetired != true)
            {
                query = query.Where(p => p.IsActive);
            }
            if (!string.IsNullOrWhiteSpace(search?.Question))
            {
                query = query.Where(p => p.Question.Contains(search.Question));
            }
            return query;
        }

        public override async Task<OccurrenceResponse> InsertAsync(OccurrenceInsertRequest request, Guid userId)
        {
            await _insertValidator.ValidateAndThrowAsync(request);
            request.Question = request.Question.Trim();
            await EnsureQuestionIsFreeAsync(request.Question, null);

            var result = await base.InsertAsync(request, userId);
            InvalidateCache();
            return result;
        }

        public override async Task<OccurrenceResponse> UpdateAsync(int id, OccurrenceUpdateRequest request, Guid userId, bool isAdmin = false)
        {
            await _updateValidator.ValidateAndThrowAsync(request);
            request.Question = request.Question.Trim();

            var entity = await _dbContext.Occurrences.FirstOrDefaultAsync(x => x.Id == id)
                ?? throw new NotFoundException($"Question with id {id} was not found.");
            if (entity.Question != request.Question)
            {
                var answerCount = await CountAnswersAsync(id);
                if (answerCount > 0)
                {
                    throw FieldRules.FieldError(nameof(request.Question),
                        $"This question already has answers in {answerCount} report(s), so its wording can't change. " +
                        "Retire it and add a new question instead.");
                }
                await EnsureQuestionIsFreeAsync(request.Question, id);
            }

            var result = await base.UpdateAsync(id, request, userId, isAdmin);
            InvalidateCache();
            return result;
        }

        public override async Task DeleteAsync(int id, Guid userId, bool isAdmin = false)
        {
            var answerCount = await CountAnswersAsync(id);
            if (answerCount > 0)
            {
                throw new BusinessException(
                    $"This question has answers in {answerCount} report(s) and can't be deleted, so the report history " +
                    "stays intact. Retire it instead to hide it from new reports.");
            }

            await base.DeleteAsync(id, userId, isAdmin);
            InvalidateCache();
        }

        private Task<int> CountAnswersAsync(int occurrenceId)
            => _dbContext.ReportOccurrences.CountAsync(x => x.OccurrenceId == occurrenceId);

        private async Task EnsureQuestionIsFreeAsync(string question, int? excludeId)
        {
            if (await _dbContext.Occurrences.AnyAsync(x => x.Question == question && x.Id != excludeId))
            {
                throw FieldRules.FieldError(nameof(OccurrenceInsertRequest.Question), "This question already exists.");
            }
        }

        private static void InvalidateCache() => Interlocked.Increment(ref _cacheVersion);
    }
}
