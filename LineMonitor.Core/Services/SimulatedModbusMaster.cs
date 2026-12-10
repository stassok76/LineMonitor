using LineMonitor.Core.Models;
using LineMonitor.Modbus;

namespace LineMonitor.Core.Services;

/// <summary>
/// 纯内存 Modbus 模拟器，模拟 18650 测试/热缩工位，无需硬件即可完整运行上位机。
/// 在 appsettings.json 中将 Plc.Mode 设为 "Sim" 即可启用。
/// </summary>
public class SimulatedModbusMaster : ModbusMaster
{
    private readonly object _sync = new();
    private readonly Random _rng;
    private bool _connected;

    // 线圈：0=Start, 1=Stop, 2=Reset, 3=Cylinder
    private readonly bool[] _coils = new bool[4];
    // 离散输入：0=Curtain, 1=EStop, 2=Cylinder
    private readonly bool[] _di = new bool[PlcAddress.DiCount];
    // 输入寄存器：0=State, 1=AlarmWord, 2=Voltage(mV), 3=Resistance(0.1mΩ), 4=Temp(0.1℃), 5=Result, 6=Heartbeat
    private readonly ushort[] _ir = new ushort[PlcAddress.IrCount];
    // 保持寄存器（配方）：0=TempMax(0.1℃), 1=VoltMin(mV), 2=ResistMax(0.1mΩ)
    private readonly ushort[] _hr = { 800, 3000, 400 };

    private DeviceState _state = DeviceState.Idle;
    private AlarmBits _alarms = AlarmBits.None;
    private double _temp = 28.0;
    private int _cycleTick;

    public override int TimeoutMs { get; set; } = 1000;
    public override bool IsConnected => _connected;

    public SimulatedModbusMaster(int? seed = null)
    {
        _rng = seed.HasValue ? new Random(seed.Value) : new Random();
        SyncRegisters();
    }

    public override Task ConnectAsync()
    {
        _connected = true;
        return Task.CompletedTask;
    }

    public override void Disconnect()
    {
        _connected = false;
    }

    protected override Task<byte[]> SendAsync(byte[] pdu)
    {
        if (!_connected)
            throw new InvalidOperationException("模拟设备未连接");

        lock (_sync)
        {
            byte fc = pdu[0];
            return Task.FromResult(fc switch
            {
                0x01 => HandleReadBits(fc, _coils, pdu),
                0x02 => HandleReadBits(fc, _di, pdu),
                0x03 => HandleReadRegisters(fc, _hr, pdu),
                0x04 => HandleReadInputRegisters(pdu),
                0x05 => HandleWriteSingleCoil(pdu),
                0x06 => HandleWriteSingleRegister(pdu),
                0x10 => HandleWriteMultipleRegisters(pdu),
                _ => throw new ModbusException(1)
            });
        }
    }

    private byte[] HandleReadInputRegisters(byte[] pdu)
    {
        StepSimulation();
        return HandleReadRegisters(0x04, _ir, pdu);
    }

    private static byte[] HandleReadBits(byte fc, bool[] source, byte[] pdu)
    {
        ushort start = ReadUInt16(pdu, 1);
        ushort count = ReadUInt16(pdu, 3);
        if (start + count > source.Length)
            throw new ModbusException(2);

        int byteCount = (count + 7) / 8;
        byte[] resp = new byte[2 + byteCount];
        resp[0] = fc;
        resp[1] = (byte)byteCount;

        for (int i = 0; i < count; i++)
        {
            if (source[start + i])
                resp[2 + i / 8] |= (byte)(1 << (i % 8));
        }
        return resp;
    }

    private static byte[] HandleReadRegisters(byte fc, ushort[] source, byte[] pdu)
    {
        ushort start = ReadUInt16(pdu, 1);
        ushort count = ReadUInt16(pdu, 3);
        if (start + count > source.Length)
            throw new ModbusException(2);

        byte[] resp = new byte[2 + count * 2];
        resp[0] = fc;
        resp[1] = (byte)(count * 2);

        for (int i = 0; i < count; i++)
        {
            ushort val = source[start + i];
            resp[2 + i * 2] = (byte)(val >> 8);
            resp[3 + i * 2] = (byte)val;
        }
        return resp;
    }

    private byte[] HandleWriteSingleCoil(byte[] pdu)
    {
        ushort addr = ReadUInt16(pdu, 1);
        ushort raw = ReadUInt16(pdu, 3);
        if (addr >= _coils.Length)
            throw new ModbusException(2);

        bool val = raw == 0xFF00;
        _coils[addr] = val;

        if (addr == PlcAddress.StartCmd && val)
        {
            _coils[addr] = false;
            if (_state == DeviceState.Idle)
            {
                _state = DeviceState.Running;
                _cycleTick = 0;
            }
        }
        else if (addr == PlcAddress.StopCmd && val)
        {
            _coils[addr] = false;
            if (_state == DeviceState.Running)
                _state = DeviceState.Idle;
            _di[PlcAddress.Cylinder] = false;
        }
        else if (addr == PlcAddress.ResetCmd && val)
        {
            _coils[addr] = false;
            _alarms = AlarmBits.None;
            _di[PlcAddress.EStop] = false;
            _di[PlcAddress.Curtain] = false;
            if (_temp >= _hr[PlcAddress.TempMax] / 10.0)
                _temp = 45.0;
            _state = DeviceState.Idle;
        }
        else if (addr == PlcAddress.CylinderCmd)
        {
            _di[PlcAddress.Cylinder] = val;
        }

        SyncRegisters();
        return pdu;
    }

    private byte[] HandleWriteSingleRegister(byte[] pdu)
    {
        ushort addr = ReadUInt16(pdu, 1);
        ushort val = ReadUInt16(pdu, 3);
        if (addr >= _hr.Length)
            throw new ModbusException(2);

        _hr[addr] = val;
        return pdu;
    }

    private byte[] HandleWriteMultipleRegisters(byte[] pdu)
    {
        ushort start = ReadUInt16(pdu, 1);
        ushort count = ReadUInt16(pdu, 3);
        if (start + count > _hr.Length)
            throw new ModbusException(2);

        for (int i = 0; i < count; i++)
            _hr[start + i] = ReadUInt16(pdu, 6 + i * 2);

        return new byte[] { 0x10, pdu[1], pdu[2], pdu[3], pdu[4] };
    }

    private void StepSimulation()
    {
        _ir[PlcAddress.Heartbeat]++;

        double tempMax = _hr[PlcAddress.TempMax] / 10.0;
        double voltMin = _hr[PlcAddress.VoltMin] / 1000.0;
        double resistMax = _hr[PlcAddress.ResistMax] / 10.0;

        if (_state == DeviceState.Running)
        {
            // 运行时缓慢升温并在工作区间波动
            _temp += 0.8 + _rng.NextDouble() * 0.6;
            if (_temp >= tempMax)
            {
                _alarms |= AlarmBits.OverTemp;
                _state = DeviceState.Alarm;
                _di[PlcAddress.Cylinder] = false;
            }
            else
            {
                // 每 4 次轮询模拟一颗 18650 电芯：前 2 拍夹紧测电压/内阻，后 2 拍松开出料
                int phase = _cycleTick % 4;
                if (phase == 0)
                {
                    _di[PlcAddress.Cylinder] = true;
                    SimulateCellMeasurement(voltMin, resistMax);
                }
                else if (phase == 2)
                {
                    _di[PlcAddress.Cylinder] = false;
                }
                _cycleTick++;
            }
        }
        else
        {
            // 待机/报警时自然降温
            _temp = Math.Max(26.0, _temp - 1.5);
            if (_state == DeviceState.Alarm && _temp <= 50.0 && _alarms == AlarmBits.OverTemp)
            {
                _alarms = AlarmBits.None;
                _state = DeviceState.Idle;
            }
        }

        SyncRegisters();
    }

    private void SimulateCellMeasurement(double voltMin, double resistMax)
    {
        // ~15% 概率模拟电压偏低或内阻偏高 NG
        bool forceVoltNg = _rng.NextDouble() < 0.08;
        bool forceResistNg = _rng.NextDouble() < 0.08;

        double voltage = forceVoltNg
            ? Math.Max(2.5, voltMin - 0.15 - _rng.NextDouble() * 0.2)
            : voltMin + 0.3 + _rng.NextDouble() * 0.7;

        double resistance = forceResistNg
            ? resistMax + 5.0 + _rng.NextDouble() * 12.0
            : Math.Max(10.0, resistMax - 18.0 + _rng.NextDouble() * 12.0);

        _alarms &= ~(AlarmBits.VoltageNg | AlarmBits.ResistanceNg);
        if (voltage < voltMin) _alarms |= AlarmBits.VoltageNg;
        if (resistance > resistMax) _alarms |= AlarmBits.ResistanceNg;

        _ir[PlcAddress.Voltage] = (ushort)Math.Round(voltage * 1000);
        _ir[PlcAddress.Resistance] = (ushort)Math.Round(resistance * 10);
        _ir[PlcAddress.Result] = (_alarms.HasFlag(AlarmBits.VoltageNg) || _alarms.HasFlag(AlarmBits.ResistanceNg))
            ? (ushort)1
            : (ushort)0;
    }

    private void SyncRegisters()
    {
        _ir[PlcAddress.State] = (ushort)_state;
        _ir[PlcAddress.AlarmWord] = (ushort)_alarms;
        _ir[PlcAddress.Temperature] = (ushort)(short)Math.Round(_temp * 10);
    }

    private static ushort ReadUInt16(byte[] buf, int offset)
        => (ushort)((buf[offset] << 8) | buf[offset + 1]);
}
