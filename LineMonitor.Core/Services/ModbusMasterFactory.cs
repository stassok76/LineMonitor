using LineMonitor.Core.Config;
using LineMonitor.Modbus;

namespace LineMonitor.Core.Services;

public static class ModbusMasterFactory
{
    public static ModbusMaster Create(PlcSettings s)
    {
        ModbusMaster master = s.Mode.ToUpperInvariant() switch
        {
            "TCP" => new ModbusTcpMaster(s.Host, s.Port),
            "SIM" => new SimulatedModbusMaster(),
            _ => new ModbusRtuMaster(s.PortName, s.BaudRate)
        };

        master.UnitId = s.UnitId;
        master.TimeoutMs = s.TimeoutMs;
        return master;
    }
}