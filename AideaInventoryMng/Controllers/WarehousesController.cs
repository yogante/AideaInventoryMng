using AideaInventoryMng.Data;
using AideaInventoryMng.DTO.Products;
using AideaInventoryMng.DTO.Warehouses;
using AideaInventoryMng.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AideaInventoryMng.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]

    public class WarehousesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public WarehousesController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<WarehouseResponse>>> GetWarehouses() 
        {
            var warehouses = await _context.Warehouses
                .Where(w => w.DeletedAt == null)
                .Select(w => new WarehouseResponse
                  {
                      Id = w.Id,
                      Name = w.Name,
                      Code = w.Code,
                      Address = w.Address,
                      Description = w.Description,
                      CreatedAt = w.CreatedAt,
                      UpdatedAt = w.UpdatedAt

                  }).ToListAsync();

            return Ok(warehouses);
        }

        // 商品詳細取得
        [HttpGet("{id}")]
        public async Task<ActionResult<WarehouseResponse>> GetWarehouse(long id)
        {
            var warehouse = await _context.Warehouses
                .Where(w => w.Id == id && w.DeletedAt == null)
                .Select(w => new WarehouseResponse 
                {
                    Id = w.Id,
                    Name = w.Name,
                    Code = w.Code,
                    Address = w.Address,
                    Description = w.Description,
                    CreatedAt = w.CreatedAt,
                    UpdatedAt = w.UpdatedAt
                }).FirstOrDefaultAsync();

            //存在しない場合は404を返す
            if (warehouse == null)
            {
                return NotFound();
            }

            // 存在する場合は200を返す
            return Ok(warehouse);

        }

        // 倉庫登録
        [HttpPost]
        public async Task<ActionResult<WarehouseResponse>> CreateWarehouse(CreateWarehouseRequest request)
        {
            var warehouse = new Warehouse
            {
                Name = request.Name,
                Code = request.Code,
                Address = request.Address,
                Description = request.Description,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            //倉庫を登録対象に追加
            _context.Warehouses.Add(warehouse);

            //データベースに保存
            await _context.SaveChangesAsync();

            //Entity からResponseDTOに変換
            var response = new WarehouseResponse
            {
                Name = warehouse.Name,
                Code = warehouse.Code,
                Address = warehouse.Address,
                Description = warehouse.Description,
                CreatedAt = warehouse.CreatedAt,
                UpdatedAt = warehouse.UpdatedAt
            };

            // 登録した倉庫を返す （HTTP 201）
            return CreatedAtAction(
                nameof(GetWarehouse),
                new { id = warehouse.Id },
                warehouse
            );
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateWarehouse(long id, UpdateWarehouseRequest request)
        {
            // IDを指定して既存の倉庫を検索
            var existingWarehouse = await _context.Warehouses.FindAsync(id);

            //倉庫が存在しない場合は404を返す
            if (existingWarehouse == null)
            {
                return NotFound();
            }

            //DTOからEntityへ値を反映
            existingWarehouse.Name = request.Name;
            existingWarehouse.Code = request.Code;
            existingWarehouse.Address = request.Address;
            existingWarehouse.Description = request.Description;

            //更新日時を設定
            existingWarehouse.UpdatedAt = DateTime.UtcNow;

            //データベースに保存
            await _context.SaveChangesAsync();

            //更新成功(HTTP 204)
            return NoContent();

        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteWarehouse(long id)
        {

            // 倉庫を取得（論理削除済みは除外）
            var warehouse = await _context.Warehouses
                .FirstOrDefaultAsync(w => w.Id == id);

            // 倉庫が存在しない場合は404
            if (warehouse == null)
            {
                return NotFound();
            }

            // 有効なロケーションが存在するか確認
            var hasLocations = await _context.Locations
                .AnyAsync(l => l.WarehouseId == id);

            if (hasLocations)
            {
                return Conflict(new
                {
                    code = "HAS_LOCATIONS",
                    message = "ロケーションが登録されているため、倉庫を削除できません。"
                });
            }

            // 論理削除
            warehouse.DeletedAt = DateTime.UtcNow;
            warehouse.UpdatedAt = DateTime.UtcNow;

            // 楽観的同時実行制御
            warehouse.Version++;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return Conflict(new
                {
                    code = "CONCURRENCY_CONFLICT",
                    message = "他の処理によって倉庫情報が更新されています。再読み込みしてください。"
                });
            }

            return NoContent();
        }

    }
}
