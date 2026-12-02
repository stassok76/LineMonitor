namespace LineMonitor.Modbus;

public abstract class ModbusMaster : IDisposable
{
    public byte UnitId { get; set; } = 1;
    public abstract int TimeoutMs { get; set; }
    public abstract bool IsConnected { get; }

    public abstract Task ConnectAsync();
    public abstract void Disconnect();
    public virtual void Dispose() => Disconnect();

    protected abstract Task<byte[]> SendAsync(byte[] pdu);

    // ===================== 读（公开方法） =====================

    // 03 读保持寄存器（可读写的 16 位数值，如配方参数）
    public Task<ushort[]> ReadHoldingRegistersAsync(ushort start, ushort count)
        => ReadRegistersCoreAsync(0x03, start, count);

    // 04 读输入寄存器（只读的 16 位数值，如电压、温度）
    public Task<ushort[]> ReadInputRegistersAsync(ushort start, ushort count)
        => ReadRegistersCoreAsync(0x04, start, count);

    // 01 读线圈（可读写的开关量，如启动、停止命令）
    public Task<bool[]> ReadCoilsAsync(ushort start, ushort count)
        => ReadBitsCoreAsync(0x01, start, count);

    // 02 读离散输入（只读的开关量，如急停、光栅状态）
    public Task<bool[]> ReadDiscreteInputsAsync(ushort start, ushort count)
        => ReadBitsCoreAsync(0x02, start, count);

    // ===================== 写 =====================

    // 06 写单个保持寄存器
    public async Task WriteSingleRegisterAsync(ushort address, ushort value)
    {
        byte[] pdu =
        {
            0x06,
            (byte)(address >> 8), (byte)address,
            (byte)(value >> 8), (byte)value
        };
        await SendAsync(pdu);
    }

    // 16 写多个保持寄存器
    public async Task WriteMultipleRegistersAsync(ushort start, ushort[] values)
    {
        if (values.Length < 1 || values.Length > 123)
            throw new ArgumentOutOfRangeException(nameof(values), "一次只能写 1~123 格");

        byte[] pdu = new byte[6 + values.Length * 2];
        pdu[0] = 0x10;
        pdu[1] = (byte)(start >> 8);
        pdu[2] = (byte)start;
        pdu[3] = (byte)(values.Length >> 8);
        pdu[4] = (byte)values.Length;
        pdu[5] = (byte)(values.Length * 2);
        for (int i = 0; i < values.Length; i++)
        {
            pdu[6 + i * 2] = (byte)(values[i] >> 8);
            pdu[7 + i * 2] = (byte)values[i];
        }
        await SendAsync(pdu);
    }

    // 05 写单个线圈
    public async Task WriteSingleCoilAsync(ushort address, bool value)
    {
        ushort raw = value ? (ushort)0xFF00 : (ushort)0x0000;
        byte[] pdu =
        {
            0x05,
            (byte)(address >> 8), (byte)address,
            (byte)(raw >> 8), (byte)raw
        };
        await SendAsync(pdu);
    }

    // ===================== 内部公共实现 =====================

    // 03 / 04 共用：读 16 位寄存器
    private async Task<ushort[]> ReadRegistersCoreAsync(byte functionCode, ushort start, ushort count)
    {
        if (count < 1 || count > 125)
            throw new ArgumentOutOfRangeException(nameof(count), "一次只能读 1~125 格");

        byte[] pdu =
        {
            functionCode,
            (byte)(start >> 8), (byte)start,
            (byte)(count >> 8), (byte)count
        };
        byte[] resp = await SendAsync(pdu);

        if (resp[1] != count * 2)
            throw new IOException("回答的数据长度不对");

        ushort[] values = new ushort[count];
        for (int i = 0; i < count; i++)
            values[i] = (ushort)((resp[2 + i * 2] << 8) | resp[3 + i * 2]);
        return values;
    }

    // 01 / 02 共用：读位（开关量）
    private async Task<bool[]> ReadBitsCoreAsync(byte functionCode, ushort start, ushort count)
    {
        if (count < 1 || count > 2000)
            throw new ArgumentOutOfRangeException(nameof(count), "一次只能读 1~2000 个");

        byte[] pdu =
        {
            functionCode,
            (byte)(start >> 8), (byte)start,
            (byte)(count >> 8), (byte)count
        };
        byte[] resp = await SendAsync(pdu);

        int byteCount = (count + 7) / 8;
        if (resp[1] != byteCount)
            throw new IOException("回答的数据长度不对");

        bool[] values = new bool[count];
        for (int i = 0; i < count; i++)
        {
            byte b = resp[2 + i / 8];
            values[i] = ((b >> (i % 8)) & 1) == 1;
        }
        return values;
    }
}