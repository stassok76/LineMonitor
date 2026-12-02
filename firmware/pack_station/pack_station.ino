#include <OneWire.h>
#include <DallasTemperature.h>
#include <Wire.h>
#include <Adafruit_GFX.h>
#include <Adafruit_SSD1306.h>

// ==================== 第 1 块：引脚 + 点表 ====================

// ===== 引脚 =====
const int PIN_BTN     = 18;
const int PIN_ESTOP   = 27;
const int PIN_CURTAIN = 13;
const int PIN_RELAY   = 26;
const int PIN_RED     = 25;
const int PIN_YELLOW  = 33;
const int PIN_GREEN   = 32;
const int PIN_POT     = 34;
const int PIN_BAT     = 35;
const int PIN_DS18B20 = 23;

// ===== 点表 =====
// 线圈（上位机命令）
enum { CO_START, CO_STOP, CO_RESET, CO_CYLINDER, CO_COUNT };
bool coils[CO_COUNT];

// 离散输入（开关量反馈）
enum { DI_CURTAIN, DI_ESTOP, DI_CYLINDER, DI_COUNT };
bool discreteInputs[DI_COUNT];

// 输入寄存器（数值反馈）
enum { IR_STATE, IR_ALARM, IR_VOLTAGE, IR_RESIST, IR_TEMP, IR_RESULT, IR_HEARTBEAT, IR_COUNT };
uint16_t inputRegs[IR_COUNT];

// 保持寄存器（配方参数）
enum { HR_TEMP_MAX, HR_VOLT_MIN, HR_RESIST_MAX, HR_COUNT };
uint16_t holdingRegs[HR_COUNT] = { 800, 3000, 400 };

// ==================== 第 2 块：读传感器 ====================

OneWire oneWire(PIN_DS18B20);
DallasTemperature ds(&oneWire);

void readSensors() {
  // 开关量
  discreteInputs[DI_CURTAIN] = (digitalRead(PIN_CURTAIN) == LOW);  // 被挡 = LOW
  discreteInputs[DI_ESTOP]   = (digitalRead(PIN_ESTOP) == HIGH);   // NC 断开 = HIGH

  // 电压：读 8 次取平均，分压是 1/2，所以 ×2
  uint32_t sum = 0;
  for (int i = 0; i < 8; i++) sum += analogReadMilliVolts(PIN_BAT);
  inputRegs[IR_VOLTAGE] = (sum / 8) * 2;

  // 内阻：电位器 0~4095 映射成 100~600（即 10.0~60.0 mΩ）
  inputRegs[IR_RESIST] = map(analogRead(PIN_POT), 0, 4095, 100, 600);
}

unsigned long lastTempMs = 0;

void readTemperature() {
  if (millis() - lastTempMs < 1000) return;   // 1 秒读一次
  lastTempMs = millis();

  float t = ds.getTempCByIndex(0);            // 取上一次转换的结果
  if (t > -100) inputRegs[IR_TEMP] = (uint16_t)(t * 10);
  ds.requestTemperatures();                    // 发起下一次转换，不等它
}

// ==================== 第 3 块：状态机 ====================

enum { ST_IDLE, ST_RUN, ST_ALARM, ST_ESTOP };   // 0待机 1运行 2报警 3急停
const char* STATE_NAMES[] = { "待机", "运行", "报警", "急停" };
int state = ST_IDLE;

// 报警字的每一位
const uint16_t AL_ESTOP     = 1 << 0;
const uint16_t AL_CURTAIN   = 1 << 1;
const uint16_t AL_OVERTEMP  = 1 << 2;
const uint16_t AL_VOLT_NG   = 1 << 3;
const uint16_t AL_RESIST_NG = 1 << 4;
uint16_t alarmWord = 0;

bool cylinderCmd = false;   // 气缸应该夹紧还是松开

int lastBtn = HIGH;
unsigned long lastBtnMs = 0;

bool buttonPressed() {
  int now = digitalRead(PIN_BTN);
  bool pressed = false;
  if (lastBtn == HIGH && now == LOW && millis() - lastBtnMs > 50) {
    pressed = true;
    lastBtnMs = millis();
  }
  lastBtn = now;
  return pressed;
}

void tryReset() {
  if (discreteInputs[DI_ESTOP])   return;   // 急停没拧开，不许复位
  if (discreteInputs[DI_CURTAIN]) return;   // 光栅还挡着，不许复位
  if (inputRegs[IR_TEMP] > holdingRegs[HR_TEMP_MAX]) return;   // 还超温
  alarmWord = 0;
  state = ST_IDLE;     // 复位后回待机，不会自己启动
}

void handleCommands() {
  // 线圈里的命令是"一次性"的：取出来就清零
  bool start = coils[CO_START];
  bool stop  = coils[CO_STOP];
  bool reset = coils[CO_RESET];
  coils[CO_START] = coils[CO_STOP] = coils[CO_RESET] = false;

  // 实体按钮：同一个按钮，在不同状态下意思不同
  if (buttonPressed()) {
    if (state == ST_IDLE)      start = true;
    else if (state == ST_RUN)  stop  = true;
    else                       reset = true;
  }

  if (start && state == ST_IDLE) state = ST_RUN;
  if (stop  && state == ST_RUN)  state = ST_IDLE;
  if (reset && (state == ST_ALARM || state == ST_ESTOP)) tryReset();
}

void checkSafety() {
  // 急停：任何状态下都最优先
  if (discreteInputs[DI_ESTOP]) {
    alarmWord |= AL_ESTOP;
    state = ST_ESTOP;
    return;
  }
  // 光栅：只在运行时有效（待机时操作员可以伸手上料）
  if (state == ST_RUN && discreteInputs[DI_CURTAIN]) {
    alarmWord |= AL_CURTAIN;
    state = ST_ALARM;
  }
  // 超温
  if (inputRegs[IR_TEMP] > holdingRegs[HR_TEMP_MAX] && state != ST_ESTOP) {
    alarmWord |= AL_OVERTEMP;
    state = ST_ALARM;
  }
}

void judge() {
  uint16_t ng = 0;
  if (inputRegs[IR_VOLTAGE] < holdingRegs[HR_VOLT_MIN])   ng |= AL_VOLT_NG;
  if (inputRegs[IR_RESIST]  > holdingRegs[HR_RESIST_MAX]) ng |= AL_RESIST_NG;

  inputRegs[IR_RESULT] = ng ? 1 : 0;
  alarmWord = (alarmWord & ~(AL_VOLT_NG | AL_RESIST_NG)) | ng;
}

unsigned long lastCylMs = 0;

void updateCylinder() {
  if (state == ST_RUN) {
    // 运行时自动循环：每秒夹紧/松开一次，模拟点焊工位
    if (millis() - lastCylMs >= 1000) {
      lastCylMs = millis();
      cylinderCmd = !cylinderCmd;
    }
  } else if (state == ST_IDLE) {
    cylinderCmd = coils[CO_CYLINDER];   // 待机：听上位机手动控制
  } else {
    cylinderCmd = false;                // 报警/急停：强制松开
    coils[CO_CYLINDER] = false;
  }
}

unsigned long lastHbMs = 0;

void updatePointTable() {
  inputRegs[IR_STATE] = state;
  inputRegs[IR_ALARM] = alarmWord;
  discreteInputs[DI_CYLINDER] = cylinderCmd;

  if (millis() - lastHbMs >= 1000) {   // 心跳每秒 +1
    lastHbMs = millis();
    inputRegs[IR_HEARTBEAT]++;
  }
}

// ==================== 第 4 块：输出 ====================

void setLights(bool red, bool yellow, bool green) {
  digitalWrite(PIN_RED,    red);
  digitalWrite(PIN_YELLOW, yellow);
  digitalWrite(PIN_GREEN,  green);
}

void updateOutputs() {
  bool blink = (millis() / 250) % 2;   // 每 250ms 在 0/1 之间翻转

  switch (state) {
    case ST_IDLE:  setLights(false, true,  false); break;  // 黄灯常亮
    case ST_RUN:   setLights(false, false, true ); break;  // 绿灯常亮
    case ST_ALARM: setLights(blink, false, false); break;  // 红灯闪烁
    case ST_ESTOP: setLights(true,  false, false); break;  // 红灯常亮
  }

  digitalWrite(PIN_RELAY, cylinderCmd ? HIGH : LOW);
}

// ==================== 第 5 块：OLED ====================

Adafruit_SSD1306 display(128, 64, &Wire, -1);   // 128x64，无复位脚

const char* STATE_EN[] = { "IDLE", "RUN", "ALARM", "E-STOP" };

const char* alarmText() {
  if (alarmWord & AL_ESTOP)     return "E-STOP";
  if (alarmWord & AL_CURTAIN)   return "LIGHT CURTAIN";
  if (alarmWord & AL_OVERTEMP)  return "OVER TEMP";
  if (alarmWord & AL_VOLT_NG)   return "VOLT NG";
  if (alarmWord & AL_RESIST_NG) return "RESIST NG";
  return "-";
}

unsigned long lastOledMs = 0;

void updateOled() {
  if (millis() - lastOledMs < 300) return;   // 300ms 刷一次
  lastOledMs = millis();

  display.clearDisplay();
  display.setTextColor(SSD1306_WHITE);

  // 第一行：大字显示状态
  display.setTextSize(2);
  display.setCursor(0, 0);
  display.print(STATE_EN[state]);

  // 下面四行：小字显示数据
  display.setTextSize(1);
  display.setCursor(0, 20);
  display.printf("V:%.2fV  R:%.1fmO", inputRegs[IR_VOLTAGE] / 1000.0, inputRegs[IR_RESIST] / 10.0);
  display.setCursor(0, 32);
  display.printf("T:%.1fC  Result:%s", inputRegs[IR_TEMP] / 10.0, inputRegs[IR_RESULT] ? "NG" : "OK");
  display.setCursor(0, 44);
  display.printf("ALM:%s", alarmText());
  display.setCursor(0, 56);
  display.printf("HB:%u  CYL:%s", inputRegs[IR_HEARTBEAT], cylinderCmd ? "ON" : "OFF");

  display.display();   // 前面都是画在内存里，这一句才真正发到屏幕
}

// ==================== 第 6 块：Modbus RTU 从站 ====================
// 注意：串口专门用于 Modbus，程序里不能再用 Serial.print 打印文字

const uint8_t SLAVE_ID = 1;

// ---------- 6.1 CRC 和发送工具 ----------

uint16_t crc16(const uint8_t* data, int len) {
  uint16_t crc = 0xFFFF;
  for (int i = 0; i < len; i++) {
    crc ^= data[i];
    for (int b = 0; b < 8; b++)
      crc = (crc & 1) ? (crc >> 1) ^ 0xA001 : crc >> 1;
  }
  return crc;
}

uint16_t getU16(const uint8_t* p) { return (p[0] << 8) | p[1]; }   // 高字节在前

void sendFrame(uint8_t* buf, int len) {   // 自动补上 CRC 再发出去
  uint16_t crc = crc16(buf, len);
  buf[len]     = crc & 0xFF;   // CRC 低字节在前（RTU 规定）
  buf[len + 1] = crc >> 8;
  Serial.write(buf, len + 2);
}

void sendException(uint8_t fc, uint8_t code) {   // 异常回复：功能码 | 0x80
  uint8_t buf[5] = { SLAVE_ID, (uint8_t)(fc | 0x80), code };
  sendFrame(buf, 3);
}

// ---------- 6.2 四个处理函数 ----------

// 01 / 02：读位
void replyBits(uint8_t fc, bool* arr, int size, uint16_t start, uint16_t qty) {
  if (qty < 1 || start + qty > size) { sendException(fc, 0x02); return; }

  uint8_t buf[260] = { SLAVE_ID, fc, (uint8_t)((qty + 7) / 8) };
  for (int i = 0; i < qty; i++)
    if (arr[start + i]) buf[3 + i / 8] |= 1 << (i % 8);
  sendFrame(buf, 3 + buf[2]);
}

// 03 / 04：读寄存器
void replyRegs(uint8_t fc, uint16_t* arr, int size, uint16_t start, uint16_t qty) {
  if (qty < 1 || start + qty > size) { sendException(fc, 0x02); return; }

  uint8_t buf[260] = { SLAVE_ID, fc, (uint8_t)(qty * 2) };
  for (int i = 0; i < qty; i++) {
    buf[3 + i * 2] = arr[start + i] >> 8;     // 高字节
    buf[4 + i * 2] = arr[start + i] & 0xFF;   // 低字节
  }
  sendFrame(buf, 3 + qty * 2);
}

// 05：写单个线圈
void writeCoil(uint8_t* req, uint16_t addr, uint16_t value) {
  if (addr >= CO_COUNT) { sendException(0x05, 0x02); return; }
  if (value != 0xFF00 && value != 0x0000) { sendException(0x05, 0x03); return; }
  coils[addr] = (value == 0xFF00);
  sendFrame(req, 6);   // 正常回复 = 把请求原样发回去
}

// 06：写单个保持寄存器
void writeReg(uint8_t* req, uint16_t addr, uint16_t value) {
  if (addr >= HR_COUNT) { sendException(0x06, 0x02); return; }
  holdingRegs[addr] = value;
  sendFrame(req, 6);   // 正常回复 = 把请求原样发回去
}

// ---------- 6.3 分发：看功能码交给谁 ----------

void handleFrame(uint8_t* req, int len) {
  if (len < 8) return;                 // 我们支持的请求都是 8 字节
  if (req[0] != SLAVE_ID) return;      // 不是发给我的，不理

  uint16_t crc = crc16(req, len - 2);
  if (req[len - 2] != (crc & 0xFF) || req[len - 1] != (crc >> 8)) return;   // CRC 错，不回

  uint8_t  fc    = req[1];
  uint16_t start = getU16(&req[2]);
  uint16_t value = getU16(&req[4]);    // 读请求里是"数量"，写请求里是"值"

  switch (fc) {
    case 0x01: replyBits(fc, coils, CO_COUNT, start, value); break;
    case 0x02: replyBits(fc, discreteInputs, DI_COUNT, start, value); break;
    case 0x03: replyRegs(fc, holdingRegs, HR_COUNT, start, value); break;
    case 0x04: replyRegs(fc, inputRegs, IR_COUNT, start, value); break;
    case 0x05: writeCoil(req, start, value); break;
    case 0x06: writeReg(req, start, value); break;
    default:   sendException(fc, 0x01);   // 不支持的功能码
  }
}

// ---------- 6.4 收帧：靠"静默时间"断帧 ----------

uint8_t rxBuf[256];
int rxLen = 0;
unsigned long lastRxUs = 0;

void pollModbus() {
  while (Serial.available()) {
    if (rxLen < (int)sizeof(rxBuf)) rxBuf[rxLen++] = Serial.read();
    else Serial.read();          // 太长就丢掉
    lastRxUs = micros();
  }

  // 超过 3ms 没有新字节到来 → 认为这一帧收完了
  if (rxLen > 0 && micros() - lastRxUs > 3000) {
    handleFrame(rxBuf, rxLen);
    rxLen = 0;
  }
}

// ==================== setup / loop ====================

void setup() {
  Serial.begin(115200);          // Modbus RTU：115200, 8N1
  pinMode(PIN_BTN, INPUT_PULLUP);
  pinMode(PIN_ESTOP, INPUT_PULLUP);
  pinMode(PIN_CURTAIN, INPUT_PULLUP);
  pinMode(PIN_RELAY, OUTPUT);  digitalWrite(PIN_RELAY, LOW);
  pinMode(PIN_RED, OUTPUT);
  pinMode(PIN_YELLOW, OUTPUT);
  pinMode(PIN_GREEN, OUTPUT);

  ds.begin();
  ds.setWaitForConversion(false);   // 关键：不等待转换
  ds.requestTemperatures();

  display.begin(SSD1306_SWITCHCAPVCC, 0x3C);
  display.clearDisplay();
  display.display();
}

void loop() {
  pollModbus();        // 处理上位机请求
  readSensors();       // 读输入
  readTemperature();
  handleCommands();    // 处理命令
  checkSafety();       // 安全联锁
  judge();             // 判定
  updateCylinder();    // 算气缸
  updatePointTable();  // 更新点表
  updateOutputs();     // 刷新输出
  updateOled();        // 刷新屏幕
}
