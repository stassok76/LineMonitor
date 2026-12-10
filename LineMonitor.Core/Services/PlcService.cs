using LineMonitor.Core.Models;
using LineMonitor.Modbus;

namespace LineMonitor.Core.Services;

public class PlcService
{
    private readonly ModbusMaster _master;

    public PlcService(ModbusMaster master)
    {
        _master = master;
    }
    public async Task<LineStatus> ReadStatusAsync()
    {
        bool[] di = await _master.ReadDiscreteInputsAsync(0, PlcAddress.DiCount);
        ushort[] ir = await _master.ReadInputRegistersAsync(0, PlcAddress.IrCount);

        var state = (DeviceState)ir[PlcAddress.State];

        return new LineStatus
        {
            State = state,
            Alarms = (AlarmBits)ir[PlcAddress.AlarmWord],
            Voltage = ir[PlcAddress.Voltage] / 1000.0,
            Resistance = ir[PlcAddress.Resistance] / 10.0,
            IsNg = ir[PlcAddress.Result] != 0,
            Heartbeat = ir[PlcAddress.Heartbeat],

            LightCurtainBlocked = di[PlcAddress.Curtain],
            EStopPressed = di[PlcAddress.EStop],
            CylinderClamped = di[PlcAddress.Cylinder],

            // 老字段从新数据推算出来
            Running = state == DeviceState.Running,
            Alarm = state is DeviceState.Alarm or DeviceState.EStop,
            Temperature = (short)ir[PlcAddress.Temperature] / 10.0,
            Count = 0,
            Time = DateTime.Now
        };
    }

    public Task StartAsync() => _master.WriteSingleCoilAsync(PlcAddress.StartCmd, true);

    public Task StopAsync() => _master.WriteSingleCoilAsync(PlcAddress.StopCmd, true);

    public Task ResetAsync() => _master.WriteSingleCoilAsync(PlcAddress.ResetCmd, true);

    public Task SetCylinderAsync(bool clamp) => _master.WriteSingleCoilAsync(PlcAddress.CylinderCmd, clamp);

    public bool IsConnected => _master.IsConnected;

    public Task ConnectAsync() => _master.ConnectAsync();

    // 从设备读当前参数（03）
    public async Task<Recipe> ReadRecipeAsync()
    {
        ushort[] hr = await _master.ReadHoldingRegistersAsync(PlcAddress.TempMax, 3);
        return new Recipe
        {
            Name = "设备当前参数",
            TempMax = hr[0] / 10.0,
            VoltMin = hr[1] / 1000.0,
            ResistMax = hr[2] / 10.0
        };
    }

    // 下发配方到设备（06 × 3）
    public async Task WriteRecipeAsync(Recipe r)
    {
        string? error = r.Validate();
        if (error != null) throw new ArgumentException(error);

        await _master.WriteSingleRegisterAsync(PlcAddress.TempMax, (ushort)Math.Round(r.TempMax * 10));
        await _master.WriteSingleRegisterAsync(PlcAddress.VoltMin, (ushort)Math.Round(r.VoltMin * 1000));
        await _master.WriteSingleRegisterAsync(PlcAddress.ResistMax, (ushort)Math.Round(r.ResistMax * 10));
    }
}