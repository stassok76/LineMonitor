using LineMonitor.Modbus;

namespace LineMonitor.Tests;

public class Crc16Tests
{
    [Fact]
    public void Compute_StandardReadHoldingRegistersFrame_MatchesExpectedCrc()
    {
        // 从站 1，功能码 03，起始地址 0000，数量 000A -> 标准 Modbus CRC16 为 0xCDC5（低字节 0xC5，高字节 0xCD）
        byte[] frame = { 0x01, 0x03, 0x00, 0x00, 0x00, 0x0A };

        ushort crc = Crc16.Compute(frame, frame.Length);

        Assert.Equal(0xCDC5, crc);
        Assert.Equal(0xC5, (byte)crc);
        Assert.Equal(0xCD, (byte)(crc >> 8));
    }

    [Fact]
    public void Compute_WriteSingleCoilFrame_MatchesExpectedCrc()
    {
        // 从站 1，功能码 05，地址 0000，值 FF00 -> 标准 Modbus CRC16 为 0x3A8C（低字节 0x8C，高字节 0x3A）
        byte[] frame = { 0x01, 0x05, 0x00, 0x00, 0xFF, 0x00 };

        ushort crc = Crc16.Compute(frame, frame.Length);

        Assert.Equal(0x3A8C, crc);
    }
}
