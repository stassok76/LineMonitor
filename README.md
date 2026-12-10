# LineMonitor · 18650 电池 PACK 工位监控上位机

基于 **C# / .NET 8** 的工业上位机项目，提供 **WinForms** 和 **WPF（MVVM）** 两套界面，共用同一套通信与业务代码。上位机通过**手写的 Modbus RTU 协议**与 **ESP32 下位机**通信，模拟 18650 电池 PACK 产线中"电压 / 内阻测试 + 点焊"工位，实现实时监控、启停控制、安全联锁报警、配方下发、电芯测试记录与良率统计。

> 工位原型参考了我在电池 PACK 工厂工作时接触的设备：上料 → 贴青稞纸 → 电压/内阻测试分档 → 气缸夹取保护板/镍带点焊 → 套管 → 热缩 → 下料。

<!-- 演示视频：[B站 / 网盘链接](…) -->
<!-- WinForms 主界面：![WinForms](docs/winforms.png) -->
<!-- WPF 主界面：![WPF](docs/wpf.png) -->
<!-- 硬件实物：![硬件](docs/hardware.jpg) -->

## 功能

- **实时监控**：轮询 ESP32，显示设备状态（待机 / 运行 / 报警 / 急停）、电芯电压、内阻、温度、测试结果、心跳
- **启停与复位**：写线圈下发启动 / 停止 / 复位命令；界面状态只认下位机读回的真实状态
- **安全联锁报警**：急停（常闭触点）、安全光栅、超温、电压 NG、内阻 NG，按报警字逐位边沿检测，记录发生与解除；报警原因未消除时下位机拒绝复位
- **配方管理**：配方（温度上限 / 电压下限 / 内阻上限）增删改查并保存到 SQLite；可下发到设备、从设备读回；连接成功或检测到下位机重启（心跳回退）时自动下发当前配方
- **生产记录与良率**：以气缸松开（下降沿）作为一次电芯测试周期，记录每节电芯的测量值、结果、NG 原因和所用配方；统计当日产量 / 良率；支持导出 CSV
- **历史曲线**：ScottPlot 实时温度曲线 + 按时间段查询历史曲线
- **断线自动重连**：通信中断后自动重试，恢复后无需重启程序
- **模拟模式**：`Mode` 设为 `Sim` 即使用内置的模拟主站，无硬件也能运行
- **配置与日志**：`appsettings.json` 配置通信参数；Serilog 按天滚动日志
- **单元测试**：xUnit 覆盖 CRC16、Modbus 报文收发、配方校验、报警描述、生产记录与统计（14 项）

## 两套界面

| | WinForms 版（LineMonitor.APP） | WPF 版（LineMonitor.Wpf） |
|---|---|---|
| 定位 | 功能完整：监控、配方、生产记录、历史曲线 | 主监控页，MVVM 架构 |
| 界面更新 | 订阅事件 + `BeginInvoke` 回到界面线程 | 数据绑定，ViewModel 不引用任何控件 |
| 按钮 | Click 事件 | 手写 `AsyncRelayCommand`（ICommand），按设备状态自动启用 / 禁用 |
| 其他 | | 手写 `ViewModelBase`（INotifyPropertyChanged）、`ObservableCollection` 报警列表 + Dispatcher、`IValueConverter` 状态颜色 |

## 系统架构

```
┌──────────────────────────── 上位机（C# / .NET 8）────────────────────────────┐
│  LineMonitor.APP（WinForms）          LineMonitor.Wpf（WPF + MVVM）   界面层   │
│            └──────────────┬──────────────────┘                               │
│  LineMonitor.Core                                                  业务层     │
│    PollingService ─事件─→ AlarmService / ProductionService / HistoryRecorder  │
│    PlcService（点表 → LineStatus 模型，配方读写）    Repository → SQLite        │
│            │                                                                 │
│  LineMonitor.Modbus：ModbusMaster（抽象）← RTU / TCP / Simulated    通信层     │
└────────────┼─────────────────────────────────────────────────────────────────┘
             │ Modbus RTU（USB 串口 115200 8N1，从站地址 1）
┌────────────┴────────────────── 下位机（ESP32 / Arduino）─────────────────────┐
│ 手写 Modbus RTU 从站（01/02/03/04/05/06）  设备状态机  判定  报警锁存          │
│ 电位器→内阻  分压→18650 真实电压  DS18B20→温度  红外→光栅  急停(NC)           │
│ 继电器→气缸电磁阀  三色灯  OLED 本地显示  实体按钮                             │
└──────────────────────────────────────────────────────────────────────────────┘
```

设计要点：

- **分层**：通信、业务、界面分属三个项目，依赖单向；Core 使用 `net8.0`，不引用任何界面库，因此 WinForms 和 WPF 两套界面、单元测试共用同一套业务代码
- **事件驱动**：轮询服务发布状态快照，报警、生产记录、存储各自订阅；订阅者之间异常隔离
- **线程安全**：状态以不可变 `record` 在线程间传递；`SemaphoreSlim` 保证同一连接上的请求串行
- **命令与状态分离**：按钮只下发一次性命令，显示只认设备反馈
- **安全逻辑放在下位机**：急停、光栅、超温由 ESP32 本地判断并强制松开气缸，不依赖上位机在线

## Modbus 点表（从站 1）

| 区域 | 地址 | 名称 | 说明 |
|---|---|---|---|
| 线圈 (01/05) | 0 | 启动 | 一次性命令，下位机读取后清零 |
| | 1 | 停止 | 同上 |
| | 2 | 复位 | 报警原因未消除时拒绝 |
| | 3 | 气缸手动 | 仅待机状态有效 |
| 离散输入 (02) | 0 | 安全光栅 | 1 = 被遮挡 |
| | 1 | 急停 | 1 = 已拍下 |
| | 2 | 气缸 | 1 = 夹紧 |
| 输入寄存器 (04) | 0 | 设备状态 | 0 待机 / 1 运行 / 2 报警 / 3 急停 |
| | 1 | 报警字 | bit0 急停、bit1 光栅、bit2 超温、bit3 电压 NG、bit4 内阻 NG |
| | 2 | 电压 | mV |
| | 3 | 内阻 | ×0.1 mΩ |
| | 4 | 温度 | ×0.1 ℃ |
| | 5 | 测试结果 | 0 OK / 1 NG |
| | 6 | 心跳 | 每秒 +1，用于判断下位机重启 |
| 保持寄存器 (03/06) | 0 | 温度上限 | ×0.1 ℃（配方） |
| | 1 | 电压下限 | mV（配方） |
| | 2 | 内阻上限 | ×0.1 mΩ（配方） |

## 硬件

| 器件 | 模拟的设备 | ESP32 引脚 |
|---|---|---|
| ESP32 DevKit | 测试仪 / IO 模块（Modbus 从站） | — |
| 18650 电芯 + 10k/10k 分压 | 电芯电压测量 | GPIO35 |
| 电位器 | 内阻测量 | GPIO34 |
| DS18B20 | 热缩温度 | GPIO23 |
| 红外避障模块 | 安全光栅 | GPIO13 |
| LA38 急停按钮（NC 触点） | 急停 | GPIO27 |
| 5V 继电器 | 气缸电磁阀 | GPIO26 |
| 红 / 黄 / 绿 LED | 三色灯 | GPIO25 / 33 / 32 |
| 0.96" OLED | 本地显示 | GPIO21 / 22 (I2C) |
| 轻触按钮 | 启动 / 停止 / 复位 | GPIO18 |

三色灯：黄灯常亮 = 待机，绿灯常亮 = 运行，红灯闪烁 = 报警，红灯常亮 = 急停。

## 技术栈

| 类别 | 技术 |
|---|---|
| 上位机 | C# 12、.NET 8、WinForms、WPF（MVVM） |
| 通信 | 手写 Modbus RTU / TCP（功能码 01/02/03/04/05/06/16，CRC16，MBAP） |
| 下位机 | ESP32 + Arduino，手写 Modbus RTU 从站 |
| 数据库 | SQLite（Microsoft.Data.Sqlite） |
| 图表 | ScottPlot 5 |
| 日志 / 配置 | Serilog、System.Text.Json |
| 测试 | xUnit |

## 项目结构

```
LineMonitor/
├── LineMonitor.Modbus/       # 通信层：手写 Modbus 协议类库（RTU / TCP）
├── LineMonitor.Core/         # 业务层（net8.0，不依赖界面）
│   ├── Config/               #   配置
│   ├── Data/                 #   SQLite 仓储：报警、历史、生产记录
│   ├── Models/               #   点表、LineStatus、DeviceState、Recipe、ProductionRecord
│   └── Services/             #   PlcService、PollingService、AlarmService、ProductionService、CsvExportService、SimulatedModbusMaster
├── LineMonitor.APP/          # WinForms 界面：主界面、配方、生产记录、历史曲线
├── LineMonitor.Wpf/          # WPF 界面（MVVM）
│   ├── ViewModels/           #   ViewModelBase、MainViewModel
│   ├── Commands/             #   AsyncRelayCommand
│   └── Converters/           #   StateToBrushConverter
├── LineMonitor.Tests/        # xUnit 单元测试
├── firmware/pack_station/    # ESP32 下位机固件
├── LineMonitor.SerialTool/   # 串口调试助手
├── LineMonitor.TcpTool/      # TCP 调试助手
└── LineMonitor.Playground/   # 控制台练习
```

## 运行

1. 用 Arduino IDE 打开 `firmware/pack_station/pack_station.ino`，开发板选 ESP32 Dev Module 上传（依赖库：OneWire、DallasTemperature、Adafruit SSD1306、Adafruit GFX）
2. 修改 `LineMonitor.APP/appsettings.json` 中的 `PortName` 为 ESP32 对应的串口；没有硬件时把 `Mode` 改为 `Sim`
3. Visual Studio 2022 打开 `LineMonitor.sln`，启动项目选 `LineMonitor.APP`（WinForms）或 `LineMonitor.Wpf`（WPF）运行

## 版本

- `v2.0-18650PACK`：ESP32 实物下位机
- `v1.0-通用产线`：早期版本，Modbus TCP 连接 WSL2 中的 OpenPLC 软 PLC，无需硬件
