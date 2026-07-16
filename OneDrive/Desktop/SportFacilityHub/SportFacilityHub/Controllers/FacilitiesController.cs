using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SportFacilityHub.Models;
using SportFacilityHub.Services;

namespace SportFacilityHub.Controllers
{
    /// <summary>Facility & Resource Management (module d).</summary>
    [Authorize]
    public class FacilitiesController : Controller
    {
        private readonly IFacilityService _facilities;

        public FacilitiesController(IFacilityService facilities) => _facilities = facilities;

        public async Task<IActionResult> Index(string category)
        {
            ViewBag.Category = category ?? "All";
            return View(await _facilities.ListAsync(category));
        }

        public async Task<IActionResult> Details(int id)
        {
            var facility = await _facilities.GetAsync(id);
            if (facility == null) return NotFound();
            return View(facility);
        }

        public IActionResult Create() => View(new Facility());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Facility facility)
        {
            if (!ModelState.IsValid) return View(facility);
            await _facilities.AddAsync(facility);
            TempData["Success"] = $"'{facility.Name}' was added.";
            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Edit(int id)
        {
            var facility = await _facilities.GetAsync(id);
            if (facility == null) return NotFound();
            return View(facility);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Facility facility)
        {
            if (id != facility.Id) return NotFound();
            if (!ModelState.IsValid) return View(facility);
            try
            {
                await _facilities.UpdateAsync(facility);
                TempData["Success"] = $"'{facility.Name}' was updated.";
                return RedirectToAction(nameof(Index));
            }
            catch (InvalidOperationException ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View(facility);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            var facility = await _facilities.GetAsync(id);
            if (facility == null) return NotFound();
            return View(facility);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await _facilities.DeleteAsync(id);
            TempData["Success"] = "Facility deleted.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetCondition(int id, string condition)
        {
            await _facilities.SetConditionAsync(id, condition);
            TempData["Success"] = "Condition updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
    }
}
