using InventoryManagementSystem.Data;
using InventoryManagementSystem.DTO;
using InventoryManagementSystem.Model;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Xunit;
using static InventoryManagementSystem.DTO.ProdcutCreateDto;

namespace InventoryManagementSystem.Controllers
{

    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly AppDBContext _db;
        public ProductsController(AppDBContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var items = await _db.Products.AsNoTracking()
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Sku,
                    p.Price,
                    p.QuantityInStock,
                    p.ReorderLevel,
                    CategoryName = p.Category!.Name
                }).ToListAsync();
            return Ok(items);
        }

        
        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _db.Products.AsNoTracking()
                .Where(p => p.Id == id)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Sku,
                    p.Description,
                    p.Price,
                    p.QuantityInStock,
                    p.ReorderLevel,
                    p.CategoryId,
                    CategoryName = p.Category!.Name
                })
                .FirstOrDefaultAsync();

            if (product == null)
                return NotFound();

            return Ok(product);
        }



        [HttpPost]
        public async Task<IActionResult> Create(ProductCreateDto dto)
        {
            var categoryExists = await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId);
            if (!categoryExists)
                return BadRequest(new { message = "Category does not exist." });

            var sku = dto.Sku.Trim();
            var skuExists = await _db.Products.AnyAsync(p => p.Sku == sku);
            if (skuExists)
                return Conflict(new { message = "SKU already exists." });

            var product = new Product
            {
                Name = dto.Name,
                Sku = sku,
                Description = dto.Description,
                Price = dto.Price,
                QuantityInStock = dto.QuantityInStock,
                ReorderLevel = dto.ReorderLevel,
                CategoryId = dto.CategoryId
            };

            _db.Products.Add(product);
            await _db.SaveChangesAsync();

            return CreatedAtAction(nameof(GetById), new { id = product.Id }, new { product.Id, product.Name });
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, ProductUpdateDto dto)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            var categoryExists = await _db.Categories.AnyAsync(c => c.Id == dto.CategoryId);
            if (!categoryExists)
                return BadRequest(new { message = "Category does not exist." });

            product.Name = dto.Name;
            product.Description = dto.Description;
            product.Price = dto.Price;
            product.ReorderLevel = dto.ReorderLevel;
            product.CategoryId = dto.CategoryId;

            await _db.SaveChangesAsync();
            return NoContent();
        }


        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            var hasHistory = await _db.StockMovements.AnyAsync(m => m.ProductId == id);
            if (hasHistory)
                return Conflict(new { message = "Cannot delete a product that has stock history." });


            _db.Products.Remove(product);
            await _db.SaveChangesAsync();

           
            return NoContent();

        }



        [HttpPost("{id:int}/stock")]
        public async Task<IActionResult> AdjustStock(int id, StockAdjustmentDto dto)
        {
            if (dto.QuantityChange == 0)
                return BadRequest(new { message = "Quantity change cannot be zero." });

            var product = await _db.Products.FindAsync(id);
            if (product == null)
                return NotFound();

            var newStock = product.QuantityInStock + dto.QuantityChange;
            if (newStock < 0)
                return BadRequest(new { message = "Stock cannot go below zero." });

            product.QuantityInStock = newStock;

            _db.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id,
                QuantityChange = dto.QuantityChange,
                StockAfter = newStock,
                Reason = dto.Reason.Trim(),
                PerformedBy = User.Identity?.Name ?? "unknown"
            });

            await _db.SaveChangesAsync();

            return Ok(new { product.Id, product.QuantityInStock });
        }

        [HttpGet("{id:int}/movements")]
        public async Task<IActionResult> GetMovements(int id)
        {
            var exists = await _db.Products.AnyAsync(p => p.Id == id);
            if (!exists)
                return NotFound();

            var items = await _db.StockMovements.AsNoTracking()
                .Where(m => m.ProductId == id)
                .OrderByDescending(m => m.CreatedAt)
                .ThenByDescending(m => m.Id)
                .Select(m => new { m.Id, m.QuantityChange, m.StockAfter, m.Reason, m.PerformedBy, m.CreatedAt })
                .ToListAsync();

            return Ok(items);
        }

        //[HttpPost]
        //public async Task<IActionResult> Create(Product product)
        //{
        //    _db.Products.Add(product);
        //    await _db.SaveChangesAsync();
        //    return CreatedAtAction(nameof(GetAll), new { id = product.Id }, product);
        //}
    }
    
}
