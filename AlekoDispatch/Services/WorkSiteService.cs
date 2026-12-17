using AlekoDispatch.Data;
using AlekoDispatch.Data.Enums;
using AlekoDispatch.Data.Models;
using AlekoDispatch.ViewModels.WorkSites;
using Microsoft.EntityFrameworkCore;

namespace AlekoDispatch.Services
{
    public class WorkSiteService : IWorkSiteService
    {
        private readonly ApplicationDbContext _context;

        public WorkSiteService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<WorkSiteQueryViewModel> GetAllAsync(
            string? searchTerm = null,
            WorkSiteStatus? status = null,
            string sortOrder = "date_desc",
            int currentPage = 1,
            int pageSize = 10)
        {
            if (currentPage < 1) currentPage = 1;
            if (pageSize < 1) pageSize = 10;

            var query = _context.WorkSites
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                var normalizedSearch = searchTerm.Trim().ToLower();
                query = query.Where(s =>
                    s.Name.ToLower().Contains(normalizedSearch) ||
                    s.Location.ToLower().Contains(normalizedSearch));
            }

            if (status.HasValue)
            {
                query = query.Where(s => s.Status == status.Value);
            }

            int totalSites = await query.CountAsync();
            int totalPages = Math.Max(1, (int)Math.Ceiling((double)totalSites / pageSize));
            if (currentPage > totalPages) currentPage = totalPages;

            query = sortOrder switch
            {
                "date_asc" => query.OrderBy(s => s.StartDate).ThenBy(s => s.Id),
                "name_asc" => query.OrderBy(s => s.Name),
                _ => query.OrderByDescending(s => s.StartDate).ThenByDescending(s => s.Id)
            };

            var workSites = await query
                .Skip((currentPage - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new WorkSiteIndexViewModel
                {
                    Id = s.Id,
                    Name = s.Name,
                    Location = s.Location,
                    Status = s.Status,
                    StartDate = s.StartDate.ToString("dd.MM.yyyy"),
                    TargetCompletionDate = s.TargetCompletionDate.HasValue
                        ? s.TargetCompletionDate.Value.ToString("dd.MM.yyyy")
                        : null,
                    CompletedDate = s.CompletedDate.HasValue
                        ? s.CompletedDate.Value.ToString("dd.MM.yyyy")
                        : null,
                    ActiveMachinesCount = s.AssignedMachines.Count,
                    TotalLogsCount = s.DailyWorkLogs.Count
                })
                .ToListAsync();

            return new WorkSiteQueryViewModel
            {
                SearchTerm = searchTerm,
                Status = status,
                SortOrder = sortOrder,
                CurrentPage = currentPage,
                PageSize = pageSize,
                TotalSites = totalSites,
                WorkSites = workSites
            };
        }

        public async Task<WorkSiteDetailsViewModel?> GetDetailsByIdAsync(int id)
        {
            return await _context.WorkSites
                .AsNoTracking()
                .Where(ws => ws.Id == id)
                .Select(ws => new WorkSiteDetailsViewModel
                {
                    Id = ws.Id,
                    Name = ws.Name,
                    Location = ws.Location,
                    Description = ws.Description,
                    Status = ws.Status,
                    StartDate = ws.StartDate.ToString("dd.MM.yyyy"),
                    TargetCompletionDate = ws.TargetCompletionDate.HasValue
                        ? ws.TargetCompletionDate.Value.ToString("dd.MM.yyyy")
                        : null,
                    CompletedDate = ws.CompletedDate.HasValue
                        ? ws.CompletedDate.Value.ToString("dd.MM.yyyy")
                        : null,
                    AssignedMachines = ws.AssignedMachines.Select(m => new WorkSiteAssignedMachineViewModel
                    {
                        Id = m.Id,
                        Model = m.Model,
                        InventoryNumber = m.InventoryNumber,
                        Type = m.Type,
                        CurrentEngineHours = m.CurrentEngineHours,
                        IsOperational = m.IsOperational
                    }).ToList(),
                    RecentLogs = ws.DailyWorkLogs
                        .OrderByDescending(l => l.LogDate)
                        .Take(5)
                        .Select(l => new WorkSiteRecentLogViewModel
                        {
                            Id = l.Id,
                            Date = l.LogDate.ToString("dd.MM.yyyy"),
                            WorkerName = l.OperatorName,
                            MachineModel = l.HeavyMachine.Model,
                            HoursWorked = l.HoursWorked,
                            Summary = l.Notes ?? string.Empty
                        }).ToList()
                })
                .FirstOrDefaultAsync();
        }

        public async Task<WorkSiteFormModel?> GetForEditByIdAsync(int id)
        {
            var entity = await _context.WorkSites.FindAsync(id);
            if (entity == null) return null;

            return new WorkSiteFormModel
            {
                Id = entity.Id,
                Name = entity.Name,
                Location = entity.Location,
                Description = entity.Description,
                StartDate = entity.StartDate,
                TargetCompletionDate = entity.TargetCompletionDate,
                CompletedDate = entity.CompletedDate,
                Status = entity.Status
            };
        }

        public async Task CreateAsync(WorkSiteFormModel model)
        {
            var entity = new WorkSite
            {
                Name = model.Name,
                Location = model.Location,
                Description = model.Description,
                StartDate = model.StartDate,
                TargetCompletionDate = model.TargetCompletionDate,
                CompletedDate = model.Status == WorkSiteStatus.Completed
                    ? (model.CompletedDate ?? DateTime.UtcNow.Date)
                    : null,
                Status = model.Status
            };

            await _context.WorkSites.AddAsync(entity);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> EditAsync(int id, WorkSiteFormModel model)
        {
            var entity = await _context.WorkSites.FindAsync(id);
            if (entity == null) return false;

            entity.Name = model.Name;
            entity.Location = model.Location;
            entity.Description = model.Description;
            entity.StartDate = model.StartDate;
            entity.TargetCompletionDate = model.TargetCompletionDate;
            entity.Status = model.Status;
            entity.CompletedDate = model.Status == WorkSiteStatus.Completed
                ? (model.CompletedDate ?? DateTime.UtcNow.Date)
                : null;

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var entity = await _context.WorkSites
                .Include(ws => ws.DailyWorkLogs)
                .FirstOrDefaultAsync(ws => ws.Id == id);

            if (entity == null)
            {
                return false;
            }

            if (entity.DailyWorkLogs.Any())
            {
                throw new InvalidOperationException(
                    $"Cannot delete work site \"{entity.Name}\" because it has {entity.DailyWorkLogs.Count} recorded daily work log(s). Delete the associated logs first.");
            }

            _context.WorkSites.Remove(entity);
            await _context.SaveChangesAsync();
            return true;
        }
    }
}