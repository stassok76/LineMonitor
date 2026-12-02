using LineMonitor.Modbus;

using var master = new ModbusRtuMaster("COM7", 115200);
await master.ConnectAsync();
Console.WriteLine("已连接 COM7");
await Task.Delay(2000);   // 等 ESP32 重启完、启动日志发完

// 读一次所有数据
await PrintAllAsync(master);

// 发送启动命令
await master.WriteSingleCoilAsync(0, true);
Console.WriteLine("已发送启动命令，看板子绿灯亮没亮");

await Task.Delay(2000);
await PrintAllAsync(master);

Console.WriteLine("按回车结束");
Console.ReadLine();

static async Task PrintAllAsync(ModbusMaster master)
{
    bool[] di = await master.ReadDiscreteInputsAsync(0, 3);
    ushort[] ir = await master.ReadInputRegistersAsync(0, 7);
    ushort[] hr = await master.ReadHoldingRegistersAsync(0, 3);

    Console.WriteLine($"光栅={di[0]} 急停={di[1]} 气缸={di[2]}");
    Console.WriteLine($"状态={ir[0]} 报警字=0x{ir[1]:X2} 电压={ir[2]}mV 内阻={ir[3] / 10.0}mΩ " +
                      $"温度={ir[4] / 10.0}℃ 判定={(ir[5] == 0 ? "OK" : "NG")} 心跳={ir[6]}");
    Console.WriteLine($"配方：温度上限={hr[0] / 10.0} 电压下限={hr[1]} 内阻上限={hr[2] / 10.0}");
    Console.WriteLine();
}