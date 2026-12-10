using LineMonitor.Core.Models;
using LineMonitor.Core.Services;
using LineMonitor.Modbus;

namespace LineMonitor.Tests;

public class ModbusMasterTests
{
    [Fact]
    public async Task SimulatedMaster_StartAndReadStatus_TransitionsToRunningAndIncrementsHeartbeat()
    {
        using var master = new SimulatedModbusMaster(seed: 42);
        await master.ConnectAsync();
        var plc = new PlcService(master);

        LineStatus before = await plc.ReadStatusAsync();
        Assert.Equal(DeviceState.Idle, before.State);

        await plc.StartAsync();
        LineStatus after = await plc.ReadStatusAsync();

        Assert.Equal(DeviceState.Running, after.State);
        Assert.True(after.Running);
        Assert.Equal((ushort)(before.Heartbeat + 1), after.Heartbeat);
    }

    [Fact]
    public async Task SimulatedMaster_WriteAndReadRecipe_RoundTripsValues()
    {
        using var master = new SimulatedModbusMaster(seed: 1);
        await master.ConnectAsync();
        var plc = new PlcService(master);

        var recipe = new Recipe
        {
            Name = "21700-高容",
            TempMax = 75.5,
            VoltMin = 3.25,
            ResistMax = 28.4
        };

        await plc.WriteRecipeAsync(recipe);
        Recipe readBack = await plc.ReadRecipeAsync();

        Assert.Equal(75.5, readBack.TempMax, precision: 1);
        Assert.Equal(3.25, readBack.VoltMin, precision: 3);
        Assert.Equal(28.4, readBack.ResistMax, precision: 1);
    }

    [Fact]
    public async Task SimulatedMaster_WriteMultipleRegisters_UpdatesHoldingRegisters()
    {
        using var master = new SimulatedModbusMaster(seed: 1);
        await master.ConnectAsync();

        await master.WriteMultipleRegistersAsync(0, new ushort[] { 850, 3100, 350 });
        ushort[] hr = await master.ReadHoldingRegistersAsync(0, 3);

        Assert.Equal(new ushort[] { 850, 3100, 350 }, hr);
    }

    [Fact]
    public async Task SimulatedMaster_InvalidAddress_ThrowsModbusExceptionCode2()
    {
        using var master = new SimulatedModbusMaster();
        await master.ConnectAsync();

        var ex = await Assert.ThrowsAsync<ModbusException>(
            () => master.ReadHoldingRegistersAsync(10, 1));

        Assert.Equal(2, ex.ErrorCode);
    }

    [Fact]
    public async Task ReadHoldingRegisters_OutOfRangeCount_ThrowsArgumentOutOfRange()
    {
        using var master = new SimulatedModbusMaster();
        await master.ConnectAsync();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => master.ReadHoldingRegistersAsync(0, 0));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => master.ReadHoldingRegistersAsync(0, 126));
    }
}
