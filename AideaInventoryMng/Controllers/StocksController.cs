using AideaInventoryMng.Data;
using AideaInventoryMng.DTO.Reservations;
using AideaInventoryMng.DTO.Stocks;
using AideaInventoryMng.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AideaInventoryMng.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class StocksController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly StockReservationValidator _reservationValidator;
        private readonly StockReleaseValidator _releaseValidator;

        public StocksController(
                ApplicationDbContext context,
                StockReservationValidator reservationValidator,
                StockReleaseValidator releaseValidator)
        {
            _context = context;
            _reservationValidator = reservationValidator;
            _releaseValidator = releaseValidator;
        }

        [HttpPost("reserve")]
        public async Task<ActionResult<StockResponse>> Reserve (
            [FromBody] CreateReservationRequest request)
        {
            // ① 商品の存在確認
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == request.ProductId);

            if (product == null)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "商品が存在しないか、削除されています。"
                });
            }

            // ② ロケーションの存在確認
            var location = await _context.Locations
                .FirstOrDefaultAsync(l => l.Id == request.LocationId);

            if (location == null)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "Locationが存在しないか、削除されています。"
                });
            }

            // ③ 倉庫の存在確認
            var warehouse = await _context.Warehouses
                .FirstOrDefaultAsync(w => w.Id == location.WarehouseId);

            if (warehouse == null)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "倉庫が存在しないか、削除されています。"
                });
            }

            // ④ トランザクション開始
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // ⑤ ロケーション行をロック
            var lockedLocationIds = await _context.Database
                .SqlQuery<long>($"""
                SELECT id as "Value"
                FROM locations
                WHERE id = {request.LocationId}
                AND deleted_at IS NULL
                FOR UPDATE
                """)
                .ToListAsync();

            if (lockedLocationIds.Count == 0)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "Locationが存在しないか、削除されています。"
                });
            }

            // ⑥ 対象倉庫が棚卸中か確認
            var isStocktakeInProgress = await _context.Stocktakes
                .AnyAsync(s =>
                    s.WarehouseId == location.WarehouseId &&
                    s.Status == "IN_PROGRESS");

            if (isStocktakeInProgress)
            {
                return Conflict(new
                {
                    code = "STOCKTAKE_IN_PROGRESS",
                    message = "対象倉庫は棚卸中のため、在庫引当できません。"
                });
            }

            // ⑦ 対象商品の在庫レコードを取得
            var stock = await _context.Stocks
                .FirstOrDefaultAsync(s =>
                    s.ProductId == request.ProductId &&
                    s.LocationId == request.LocationId);

            if (stock == null)
            {
                return Conflict(new
                {
                    code = "INSUFFICIENT_STOCK",
                    message = "対象商品の在庫が存在しないため、引当できません。"
                });
            }

            //// ⑧ 引当可能数量を計算
            //var availableQuantity = stock.AvailableQuantity;

            //// 在庫の整合性確認
            //if (availableQuantity < 0)
            //{
            //    return Conflict(new
            //    {
            //        code = "INVALID_STATE",
            //        message = "在庫数量が引当数量を下回っています。"
            //    });
            //}

            //// ⑨ 引当可能数量を確認
            //if (request.Quantity > availableQuantity)
            //{
            //    return Conflict(new
            //    {
            //        code = "INSUFFICIENT_STOCK",
            //        message = "引当可能数量を超えているため、引当できません。"
            //    });
            //}

            // TESTでDI作ったので、下記に書き換える

            // ⑧・⑨ 引当可能か判定
            var reservationResult = _reservationValidator.Validate(
                stock, request.Quantity);

            if (reservationResult == StockReservationResult.InvalidState)
            {
                return Conflict(new
                {
                    code = "INVALID_STATE",
                    message = "在庫数量が引当数量を下回っています。"
                });
            }

            if (reservationResult == StockReservationResult.InsufficientStock)
            {
                return Conflict(new
                {
                    code = "INSUFFICIENT_STOCK",
                    message = "引当可能数量を超えているため、引当できません。"
                });
            }


            // ⑩ 引当数量を加算
            stock.ReservedQuantity += request.Quantity;

            // バージョンを更新
            stock.Version++;

            // 更新日時
            stock.UpdatedAt = DateTime.UtcNow;

            try
            {
                // ⑪ 在庫をDBに保存
                await _context.SaveChangesAsync();

                // ⑫ トランザクションを確定
                await transaction.CommitAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();

                return Conflict(new
                {
                    code = "VERSION_CONFLICT",
                    message = "他の処理によって在庫が更新されています。最新の在庫情報を取得して再度実行してください。"
                });
            }

            // ⑬ レスポンスを作成
            var response = new StockResponse
            {
                Id = stock.Id,
                ProductId = product.Id,
                ProductCode = product.ProductCode,
                ProductName = product.Name,
                WarehouseId = warehouse.Id,
                WarehouseCode = warehouse.Code,
                LocationId = location.Id,
                LocationCode = location.LocationCode,
                Quantity = stock.Quantity,
                ReservedQuantity = stock.ReservedQuantity,
                AvailableQuantity = stock.AvailableQuantity,
                Version = stock.Version
            };


            return Ok(response);
        }

        [HttpPost("release")]
        public async Task<ActionResult<StockResponse>> Release (
            [FromBody] CreateReservationRequest request)
        {
            // ① 商品の存在確認
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == request.ProductId);

            if (product == null)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "商品が存在しないか、削除されています。"
                });
            }

            // ② ロケーションの存在確認
            var location = await _context.Locations
                .FirstOrDefaultAsync(l => l.Id == request.LocationId);

            if (location == null)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "Locationが存在しないか、削除されています。"
                });
            }

            // ③ 倉庫の存在確認
            var warehouse = await _context.Warehouses
                .FirstOrDefaultAsync(w => w.Id == location.WarehouseId);

            if (warehouse == null)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "倉庫が存在しないか、削除されています。"
                });
            }

            // ④ トランザクション開始
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // ⑤ ロケーション行をロック
            var lockedLocationIds = await _context.Database
                .SqlQuery<long>($"""
                SELECT id as "Value"
                FROM locations 
                WHERE id = {request.LocationId}
                AND deleted_at IS NULL
                FOR UPDATE
                """)
                .ToListAsync();

            if (lockedLocationIds.Count == 0)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "Locationが存在しないか、削除されています。"
                });
            }

            // ⑥ 対象倉庫が棚卸中か確認
            var isStocktakeInProgress = await _context.Stocktakes
                .AnyAsync(s =>
                s.WarehouseId == location.WarehouseId &&
                s.Status == "IN_PROGRESS");

            if (isStocktakeInProgress)
            {
                return Conflict(new
                {
                    code = "STOCKTAKE_IN_PROGRESS",
                    message = "対象倉庫は棚卸中のため、引当解除できません"
                });
            }

            // ⑦ 対象商品の在庫レコードを取得
            var stock = await _context.Stocks
                .FirstOrDefaultAsync(s =>
                s.ProductId == request.ProductId &&
                s.LocationId == request.LocationId);

            if(stock == null)
            {
                return Conflict(new
                {
                    code = "INSUFFICIENT_RESERVATION",
                    message = "対象商品の引当情報が存在しません。"
                });
            }

            //// ⑧ 引当数量を確認
            //if (request.Quantity > stock.ReservedQuantity)
            //{
            //    return Conflict(new
            //    {
            //        code = "INSUFFICIENT_RESERVATION",
            //        message = "解除数量が現在の引当数量を超えています。"
            //    });
            //}

            // ⑧ Validatorで引当解除の条件を確認
            var releaseResult = _releaseValidator.Validate(stock, request.Quantity);

            // 在庫データに不整合がある場合
            if (releaseResult == StockReleaseResult.InvalidState)
            {
                return Conflict(new
                {
                    code = "INVALID_STATE",
                    message = "在庫数量または引当数量に不整合があります。"
                });
            }

            // 解除数量が不正な場合
            if (releaseResult == StockReleaseResult.InvalidQuantity)
            {
                return Conflict(new
                {
                    code = "INVALID_QUANTITY",
                    message = "解除数量は1以上を指定してください。"
                });
            }


            // 引当済み数量を超えて解除しようとした場合
            if (releaseResult == StockReleaseResult.InsufficientReservation)
            {
                return Conflict(new
                {
                    code = "INSUFFICIENT_RESERVATION",
                    message = "解除数量が現在の引当数量を超えています。"
                });
            }


            // ⑨ 引当数量を減算
            stock.ReservedQuantity -= request.Quantity;

            // バージョンを更新
            stock.Version++;

            // 更新日時
            stock.UpdatedAt = DateTime.UtcNow;

            try
            {
                // ⑩ 在庫をDBに保存
                await _context.SaveChangesAsync();

                // ⑪ トランザクションを確定
                await transaction.CommitAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                await transaction.RollbackAsync();

                return Conflict(new
                {
                    code = "VERSION_CONFLICT",
                    message = "他の処理によって在庫が更新されています。最新の在庫情報を取得して再度実行してください。"
                });
            }

            var response = new StockResponse
            {
                Id = stock.Id,
                ProductId = product.Id,
                ProductCode = product.ProductCode,
                ProductName = product.Name,
                WarehouseId = warehouse.Id,
                WarehouseCode = warehouse.Code,
                LocationId = location.Id,
                LocationCode = location.LocationCode,
                Quantity = stock.Quantity,
                ReservedQuantity = stock.ReservedQuantity,
                AvailableQuantity = 
                    stock.Quantity - stock.ReservedQuantity,
                Version = stock.Version
            };

            return Ok(response); 
        }

        [HttpGet]
        public async Task<ActionResult<StockResponse>> GetStock(
            [FromQuery] long productId, [FromQuery] long locationId)
        {
            // ① パラメータ確認
            if (productId <= 0 || locationId <= 0)
            {
                return BadRequest(new
                {
                    code = "INVALID_PARAMETER",
                    message = "商品IDとロケーションIDは1以上を指定してください。"
                });
            }

            // ② 商品の存在確認
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == productId);
            if (product == null)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "商品が存在しません。"
                });
            }

            // ③ ロケーションの存在確認
            var location = await _context.Locations
               .FirstOrDefaultAsync(l => l.Id == locationId);

            if (location == null)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "ロケーションが存在しません。"
                });
            }

            // ④ 倉庫の存在確認
            var warehouse = await _context.Warehouses
                .FirstOrDefaultAsync(w => w.Id == location.WarehouseId);

            if (warehouse == null)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "倉庫が存在しません。"
                });
            }

            // ⑤ 対象商品の在庫情報を取得
            var stock = await _context.Stocks
                .FirstOrDefaultAsync(s =>
                    s.ProductId == productId &&
                    s.LocationId == locationId);

            if (stock == null)
            {
                return NotFound(new
                {
                    code = "NOT_FOUND",
                    message = "対象商品の在庫情報が存在しません。"
                });
            }

            // ⑥ レスポンスを作成
            var response = new StockResponse
            {
                Id = stock.Id,
                ProductId = product.Id,
                ProductCode = product.ProductCode,
                ProductName = product.Name,
                WarehouseId = warehouse.Id,
                WarehouseCode = warehouse.Code,
                LocationId = location.Id,
                LocationCode = location.LocationCode,
                Quantity = stock.Quantity,
                ReservedQuantity = stock.ReservedQuantity,
                AvailableQuantity =
                    stock.Quantity - stock.ReservedQuantity,
                Version = stock.Version
            };

            return Ok(response);

        }

        [HttpGet("list")]
        public async Task<ActionResult<StockListResponse>> GetStockList(
            [FromQuery] string? keyword,
            [FromQuery] long? warehouseId,
            [FromQuery] long? locationId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10)
        {
            // ① ページングパラメータ確認
            if (page < 1 || pageSize < 1 || pageSize > 100)
            {
                return BadRequest(new
                {
                    code = "INVALID_PARAMETER",
                    message = "ページ番号は1以上、表示件数は1～100を指定してください。"
                });
            }

            // ② 在庫・商品・ロケーション・倉庫を結合
            var query =
                from stock in _context.Stocks
                join product in _context.Products
                on stock.ProductId equals product.Id
                join location in _context.Locations
                    on stock.LocationId equals location.Id
                join warehouse in _context.Warehouses
                    on location.WarehouseId equals warehouse.Id
                where product.DeletedAt == null
                    && location.DeletedAt == null
                    && warehouse.DeletedAt == null
                select new
                {
                    Stock = stock,
                    Product = product,
                    Location = location,
                    Warehouse = warehouse
                };

            // ③ 商品コード・商品名で検索
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                keyword = keyword.Trim();

                query = query.Where(x =>
                    x.Product.ProductCode.Contains(keyword) ||
                    x.Product.Name.Contains(keyword));
            }


            // ④ 倉庫で絞り込み
            if (warehouseId.HasValue)
            {
                query = query.Where(x =>
                x.Warehouse.Id == warehouseId.Value);
            }

            // ⑤ ロケーションで絞り込み
            if (locationId.HasValue)
            {
                query = query.Where(x =>
                    x.Location.Id == locationId.Value);
            }

            // ⑥ 検索結果の総件数
            var totalCount = await query.CountAsync();

            // ⑦ ページングして在庫一覧を取得
            var items = await query
                .OrderBy(x => x.Product.ProductCode)
                .ThenBy(x => x.Warehouse.Code)
                .ThenBy(x => x.Location.LocationCode)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new StockResponse
                {
                    Id = x.Stock.Id,
                    ProductId = x.Product.Id,
                    ProductCode = x.Product.ProductCode,
                    ProductName = x.Product.Name,
                    WarehouseId = x.Warehouse.Id,
                    WarehouseCode = x.Warehouse.Code,
                    LocationId = x.Location.Id,
                    LocationCode = x.Location.LocationCode,
                    Quantity = x.Stock.Quantity,
                    ReservedQuantity = x.Stock.ReservedQuantity,
                    AvailableQuantity =
                        x.Stock.Quantity - x.Stock.ReservedQuantity,
                    Version = x.Stock.Version
                })
                .ToListAsync();

            // ⑧ レスポンス作成
            var response = new StockListResponse
            {
                Items = items,
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };

            return Ok(response);
        }

    }
}
