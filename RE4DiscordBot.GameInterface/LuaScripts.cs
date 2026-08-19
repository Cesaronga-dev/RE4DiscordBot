namespace RE4DiscordBot.GameInterface;

public static class LuaScripts
{
    // ══════════════════════════════════════════
    //  HELPER — obtiene el objeto HitPoint de Leon
    // ══════════════════════════════════════════
    private const string CtxHelper = """
        local charMgr = sdk.get_managed_singleton("chainsaw.CharacterManager")
        if charMgr == nil then return "ERROR:CharacterManager no encontrado" end
        local ctxList = charMgr:get_PlayerContextList()
        if ctxList == nil then return "ERROR:PlayerContextList nil" end
        local ctx = ctxList[0]
        if ctx == nil then return "ERROR:PlayerContext nil" end
        local hp = ctx:get_HitPoint()
        if hp == nil then return "ERROR:HitPoint nil" end
        """;

    // ══════════════════════════════════════════
    //  VIDA
    // ══════════════════════════════════════════

    public static string GetHealth() => """
        local charMgr = sdk.get_managed_singleton("chainsaw.CharacterManager")
        if charMgr == nil then return "ERROR:CharacterManager no encontrado" end
        local ctxList = charMgr:get_PlayerContextList()
        if ctxList == nil then return "ERROR:PlayerContextList nil" end
        local ctx = ctxList[0]
        if ctx == nil then return "ERROR:PlayerContext nil" end
        local hp = ctx:get_HitPoint()
        if hp == nil then return "ERROR:HitPoint nil" end

        local current = hp:get_CurrentHitPoint()
        local max     = hp:get_DefaultHitPoint()
        local ratio   = hp:get_HitPointRatio()
        return tostring(current) .. "/" .. tostring(max) .. " (" .. tostring(math.floor(ratio * 100)) .. "%)"
        """;

    public static string SetHealth(float normalizedValue) => $$"""
        local charMgr = sdk.get_managed_singleton("chainsaw.CharacterManager")
        if charMgr == nil then return "ERROR:CharacterManager no encontrado" end
        local ctxList = charMgr:get_PlayerContextList()
        if ctxList == nil then return "ERROR:PlayerContextList nil" end
        local ctx = ctxList[0]
        if ctx == nil then return "ERROR:PlayerContext nil" end
        local hp = ctx:get_HitPoint()
        if hp == nil then return "ERROR:HitPoint nil" end

        local max    = hp:get_DefaultHitPoint()
        local newHp  = math.floor(max * {{normalizedValue}})
        newHp = math.max(1, math.min(newHp, max))
        hp:set_CurrentHitPoint(newHp)
        return "OK:" .. tostring(newHp) .. "/" .. tostring(max)
        """;

    public static string HealFull() => """
        local charMgr = sdk.get_managed_singleton("chainsaw.CharacterManager")
        if charMgr == nil then return "ERROR:CharacterManager no encontrado" end
        local ctxList = charMgr:get_PlayerContextList()
        if ctxList == nil then return "ERROR:PlayerContextList nil" end
        local ctx = ctxList[0]
        if ctx == nil then return "ERROR:PlayerContext nil" end
        local hp = ctx:get_HitPoint()
        if hp == nil then return "ERROR:HitPoint nil" end

        hp:resetHitPoint()
        local current = hp:get_CurrentHitPoint()
        local max     = hp:get_DefaultHitPoint()
        return "OK:" .. tostring(current) .. "/" .. tostring(max)
        """;

    // ══════════════════════════════════════════
    //  MODO DIOS
    // ══════════════════════════════════════════

    public static string SetGodMode(bool enabled) => $$"""
        local charMgr = sdk.get_managed_singleton("chainsaw.CharacterManager")
        if charMgr == nil then return "ERROR:CharacterManager no encontrado" end
        local ctxList = charMgr:get_PlayerContextList()
        if ctxList == nil then return "ERROR:PlayerContextList nil" end
        local ctx = ctxList[0]
        if ctx == nil then return "ERROR:PlayerContext nil" end
        local hp = ctx:get_HitPoint()
        if hp == nil then return "ERROR:HitPoint nil" end

        hp:set_Invincible({{(enabled ? "true" : "false")}})
        hp:set_NoDeath({{(enabled ? "true" : "false")}})
        return "OK"
        """;

    // ══════════════════════════════════════════
    //  PESETAS
    // ══════════════════════════════════════════

    public static string GetPesetas() => """
        local invMgr = sdk.get_managed_singleton("chainsaw.InventoryManager")
        if invMgr == nil then return "ERROR:InventoryManager no encontrado" end
        local ptas = invMgr:get_CurrPTAS()
        return tostring(ptas)
        """;

    public static string GivePesetas(int amount) => $$"""
        local invMgr = sdk.get_managed_singleton("chainsaw.InventoryManager")
        if invMgr == nil then return "ERROR:InventoryManager no encontrado" end
        invMgr:addPTAS({{amount}})
        local total = invMgr:get_CurrPTAS()
        return "OK:" .. tostring(total)
        """;

    public static string RemovePesetas(int amount) => $$"""
        local invMgr = sdk.get_managed_singleton("chainsaw.InventoryManager")
        if invMgr == nil then return "ERROR:InventoryManager no encontrado" end
        invMgr:reducePTAS({{amount}})
        local total = invMgr:get_CurrPTAS()
        return "OK:" .. tostring(total)
        """;

    // ══════════════════════════════════════════
    //  INVENTARIO
    // ══════════════════════════════════════════

    public static string GiveItem(int itemId, int count = 1) => $$"""
        local itemMgr = sdk.get_managed_singleton("chainsaw.ItemManager")
        if itemMgr == nil then return "ERROR:ItemManager no encontrado" end
        local ok, err = pcall(function()
            itemMgr:addItem(0, {{itemId}}, {{count}})
        end)
        if ok then return "OK" else return "ERROR:" .. tostring(err) end
        """;

    // ══════════════════════════════════════════
    //  MUNICION
    // ══════════════════════════════════════════

    public static string GiveAmmoForEquipped(int amount = 30) => $$"""
        local equipMgr = sdk.get_managed_singleton("chainsaw.EquipmentManager")
        if equipMgr == nil then return "ERROR:EquipmentManager no encontrado" end
        local ok, err = pcall(function()
            local weapon = equipMgr:get_EquipWeapon(0)
            if weapon == nil then error("Sin arma equipada") end
            local current = weapon:get_RemainBullet()
            weapon:set_RemainBullet(current + {{amount}})
        end)
        if ok then return "OK" else return "ERROR:" .. tostring(err) end
        """;

    // ══════════════════════════════════════════
    //  ENEMIGOS
    // ══════════════════════════════════════════

    public static string KillAllEnemies() => """
        local charMgr = sdk.get_managed_singleton("chainsaw.CharacterManager")
        if charMgr == nil then return "ERROR:CharacterManager no encontrado" end
        local enemyList = charMgr:get_EnemyContextList()
        if enemyList == nil then return "ERROR:EnemyContextList nil" end

        local count = 0
        local total = enemyList:get_Count()
        for i = 0, total - 1 do
            local enemy = enemyList[i]
            if enemy ~= nil then
                pcall(function()
                    local hp = enemy:get_HitPoint()
                    if hp ~= nil then
                        hp:dead()
                        count = count + 1
                    end
                end)
            end
        end
        return "OK:" .. tostring(count)
        """;

    public static string DamageAllEnemies(float damagePercent = 0.5f) => $$"""
        local charMgr = sdk.get_managed_singleton("chainsaw.CharacterManager")
        if charMgr == nil then return "ERROR:CharacterManager no encontrado" end
        local enemyList = charMgr:get_EnemyContextList()
        if enemyList == nil then return "ERROR:EnemyContextList nil" end

        local count = 0
        local total = enemyList:get_Count()
        for i = 0, total - 1 do
            local enemy = enemyList[i]
            if enemy ~= nil then
                pcall(function()
                    local hp = enemy:get_HitPoint()
                    if hp ~= nil then
                        local current = hp:get_CurrentHitPoint()
                        local damage  = math.floor(current * {{damagePercent}})
                        hp:addDamage(damage)
                        count = count + 1
                    end
                end)
            end
        end
        return "OK:" .. tostring(count)
        """;

    // ══════════════════════════════════════════
    //  SPAWN DE ENEMIGOS
    // ══════════════════════════════════════════

    public static string SpawnEnemies(int cantidad = 1) => $$"""
    local charMgr = sdk.get_managed_singleton("chainsaw.CharacterManager")
    if charMgr == nil then return "ERROR:CharacterManager no encontrado" end

    local ctxList = charMgr:get_PlayerContextList()
    local playerCtx = ctxList[0]
    if playerCtx == nil then return "ERROR:PlayerContext nil" end

    local pos = playerCtx:get_BodyCenterPosition()
    local px, py, pz = pos.x, pos.y, pos.z

    local enemyList = charMgr:get_EnemyContextList()
    if enemyList == nil or enemyList:get_Count() == 0 then
        return "ERROR:No hay enemigos en escena para clonar"
    end

    local cantidad = math.min({{cantidad}}, 3)
    local spawneados = 0

    local offsets = {
        {3, 0, 0},
        {-3, 0, 0},
        {0, 0, 3}
    }

    for i = 1, cantidad do
        local ok, err = pcall(function()
            local totalEnemigos = charMgr:get_EnemyContextList():get_Count()
            local idx = (i - 1) % totalEnemigos
            local template = charMgr:get_EnemyContextList()[idx]
            if template == nil then error("Template nil") end

            local spawnParam = template:get_CharacterSpawnParam()
            if spawnParam == nil then error("SpawnParam nil") end

            local go = template:get_SpawnParamGameObject()
            if go == nil then error("SpawnParamGameObject nil") end

            local transform = go:get_Transform()
            if transform == nil then error("Transform nil") end

            local offset = offsets[i]
            local newPos = Vector3f.new(
                px + offset[1],
                py + offset[2],
                pz + offset[3]
            )
            transform:set_Position(newPos)

            local contextID = charMgr:generateDynamicContextID()
            charMgr:requestSpawn(spawnParam, contextID)
            spawneados = spawneados + 1
        end)
    end

    if spawneados > 0 then
        return "OK:" .. tostring(spawneados)
    else
        return "ERROR:No se pudo spawnear ningún enemigo"
    end
    """;

    // ══════════════════════════════════════════
    //  BAILE IMPROVISADO
    //  - Quita 50% HP a Leon
    //  - Triplica MoveIntensity de todos los enemigos
    //  - Restaura después de 60 segundos
    // ══════════════════════════════════════════

    public static string BaileImprovisado() => """
        local charMgr = sdk.get_managed_singleton("chainsaw.CharacterManager")
        if charMgr == nil then return "ERROR:CharacterManager no encontrado" end

        -- 1. Quitar 50% HP a Leon
        local playerList = charMgr:get_PlayerContextList()
        local player = playerList[0]
        if player == nil then return "ERROR:PlayerContext nil" end
        local hp = player:get_HitPoint()
        if hp == nil then return "ERROR:HitPoint nil" end
        local currentHP = hp:get_CurrentHitPoint()
        local newHP = math.max(1, math.floor(currentHP * 0.5))
        hp:set_CurrentHitPoint(newHP)

        -- 2. Guardar velocidades originales y triplicar
        local enemyList = charMgr:get_EnemyContextList()
        local originals = {}
        local totalEnemies = enemyList:get_Count()
        for i = 0, totalEnemies - 1 do
            local ctx = enemyList[i]
            if ctx ~= nil then
                local ok, val = pcall(function()
                    return ctx:get_field("<MoveIntensity>k__BackingField")
                end)
                local orig = (ok and val ~= nil) and val or 1.0
                originals[i] = orig
                pcall(function()
                    ctx:set_field("<MoveIntensity>k__BackingField", math.max(orig, 1.0) * 3.0)
                end)
            end
        end

        -- 3. Restaurar después de 60 segundos via BeginRendering
        local startTime = os.clock()
        local restored = false
        local hookId = "baile_" .. tostring(startTime)

        re.on_application_entry("BeginRendering", function()
            if restored then return end
            if (os.clock() - startTime) < 60.0 then return end
            restored = true
            local list = charMgr:get_EnemyContextList()
            for i = 0, list:get_Count() - 1 do
                local ctx = list[i]
                if ctx ~= nil then
                    local orig = originals[i] or 1.0
                    pcall(function()
                        ctx:set_field("<MoveIntensity>k__BackingField", orig)
                    end)
                end
            end
        end)

        return "OK:" .. tostring(totalEnemies)
        """;

    // ══════════════════════════════════════════
    //  IDs DE ÍTEMS
    // ══════════════════════════════════════════
    public static class ItemIds
    {
        public const int PrimerasAyudas = 0x100;
        public const int YerbasMezcladas = 0x101;
        public const int HuevoDorado = 0x200;
        public const int MunicionPistola = 0x300;
        public const int MunicionEscopeta = 0x301;
        public const int MunicionRifle = 0x302;
        public const int GranadadeMano = 0x400;
        public const int GranadaFlash = 0x401;
    }
}