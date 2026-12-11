#!/usr/bin/env python3
"""WaveX UV-32 v8.5f Simplified Chinese (zh-CN) UI localization preprocessor.

Reads src/main.c, translates user-visible English UI string literals into
idiomatic Chinese, validates every character against the WXHZ 16x16 GB2312
external font pack (zones 0xA1, 0xA3, 0xB0..0xF7), and writes src/main_zh.c
with pure-ASCII hex escapes (e.g. \\xC6\\xB5) for locale-independent Clang builds.
"""
import os
import re
import sys

# Exact string-literal translations (English -> Chinese UTF-8).
# Deliberately excludes serial/BLE/AT/APRS protocol frames, debug logs,
# assembly snippets, TTS phoneme tables, and standard radio acronyms (VFO/FM/AM/USB/CTCSS/DCS/APRS/GPS/DTMF).
TRANSLATIONS = {
    "No sub-tone": "无亚音",
    # --- APRS regions ---
    "N America": "北美",
    "Europe": "欧洲",
    "Australia": "澳大利亚",
    "New Zealand": "新西兰",
    "Japan/China": "日本/中国",
    "Brazil": "巴西",
    "Europe 70 cm": "欧洲70cm",

    # --- FM seek / status notes ---
    "Scanning FM": "FM 扫描中",
    "Seeking up": "向上搜台",
    "Seeking down": "向下搜台",
    "Station": "已搜到电台",
    "No station found": "未找到电台",
    "FM RADIO": "FM收音",
    "FM broadcast": "FM 广播",
    "FM radio": "FM 收音机",

    # --- Home screen pills & status ---
    "SCAN": "扫描",
    "DUAL": "双守",
    "WEATHER ALERT": "天气警报",
    "Alert ended": "警报结束",
    "TX timeout": "发射超时",
    "No TX here": "禁止发射",
    "Type frequency": "请输入频率",
    "Type channel": "输入信道号",
    "No channel": "无此信道",
    "Exit FM first": "请先退出FM",
    "All channels": "全部信道",
    "Keys locked": "键盘已锁定",
    "Keys unlocked": "键盘已解锁",
    "Dual watch on": "双守候开启",
    "Dual watch off": "双守候关闭",
    "No offset here": "当前无频差",
    "Reverse on": "倒频开启",
    "Reverse off": "倒频关闭",
    "Timer done": "倒计时结束",
    "Skipped": "已跳过信道",
    "Stopped": "已停止",
    "Locked: hold *": "已锁:长按*解锁",
    "TX locked: this build": "本固件已禁发",
    "TX off: Settings > TX": "已禁发:设置>发射",
    "Busy": "信道繁忙",
    "Radio chip set up again": "射频芯片已重置",

    # --- Signal Hunter / Spectrum / S-Meter ---
    "SIGNAL HUNTER": "信号猎手",
    "up/down tune  OK reset peak": "上下:调频  OK:清峰值",
    "Peak": "峰值",
    "BALLOON FINDER": "探空气球追踪",
    "SPECTRUM": "频谱分析",
    "1/3:SQL *:BL 0:clr #:mod": "1/3静噪 *拉黑 0清 #模式",
    "P1/P2:step OK:VFO back": "P1/P2步进 OK入VFO 返回",
    "LISTENING": "正在监听",
    "strongest": "最强信号",
    "Antenna A saved": "天线A基准已保存",

    # --- Settings Menu Labels (MI_COUNT = 39) ---
    "Bluetooth": "蓝牙",
    "Mode": "工作模式",
    "Offset": "中继频差",
    "Squelch": "静噪等级",
    "Step": "频率步进",
    "Modulation": "解调模式",
    "FM watch": "FM守候",
    "Monitor": "监听模式",
    "Size": "字体大小",
    "Colour": "主题配色",
    "TX power": "发射功率",
    "Time Zone": "时区设置",
    "Zone": "信道分区",
    "Saver": "省电模式",
    "Prio": "优先信道",
    "Light": "背光时长",
    "AM Fix": "AM增益",
    "Scan": "扫描范围",
    "Scan Toggle": "开始/停止扫描",
    "Skips": "跳过信道",
    "TX TOT": "发射限时",
    "TX Band": "发射频段",
    "18-660": "全频段",
    "3m": "3分钟",
    "30s": "30秒",
    "1m": "1分钟",
    "2m": "2分钟",
    "5m": "5分钟",
    "Sq": "静噪算法",
    "Roger": "尾音提示",
    "Caller ID": "主叫显示",
    "Busy lock": "遇忙禁发",
    "Tail cut": "消除尾音",
    "Wide RX": "宽频接收",
    "Audio": "音频增益",
    "Chip": "芯片适配",
    "Mic": "话筒增益",
    "Top knob": "顶部旋钮",
    "Brightness": "屏幕亮度",

    # --- Settings Values ---
    "Studio": "自定义",
    "Channels": "信道模式",
    "Auto": "自动",
    "Wide FM": "宽带FM",
    "Narrow FM": "窄带FM",
    "On": "开启",
    "Off": "关闭",
    "Large": "大号",
    "Normal": "标准",
    "Low": "低",
    "High": "高",
    "Always": "常开",
    "App only": "仅应用",
    "All": "全部",
    "Ham": "业余",
    "Air": "航空",
    "Other": "其他",
    "None": "无",
    "Factory": "原厂",
    "Classic": "经典",
    "Locked": "锁定",
    "Wide": "宽频",
    "Auto 4829": "自动4829",
    "As in 8.4": "8.4兼容",
    "Auto 4819": "自动4819",
    "Zones": "切换区域",
    "Beep": "提示音",
    "OK: start": "OK:开始",
    "Loaded": "已加载",

    # --- Settings > Bluetooth ---
    "Status": "状态",
    "Name": "名称",
    "Chip check": "芯片检测",
    "Paired": "已连接",
    "Searching": "等待配对",
    "Unknown": "未知",
    "Matching speed...": "正在匹配波特率...",
    "Link speed ": "蓝牙速率 ",
    "Up/Down: pick   OK: change": "上下:选择   OK:修改",
    "back: Settings": "返回: 系统设置",

    # --- Settings > CTCSS / DCS ---
    "Receive": "接收亚音",
    "Transmit": "发射亚音",
    "Ch squelch": "信道亚音",
    "Auto detect": "自动扫描",
    "P1/P2:chg *:N/I 0+OK:Off": "P1/P2调 *:N/I 0+OK关",
    "P1/P2:chg  0/#:Off": "P1/P2调  0或#关闭",
    "0-7: code (023)  #: del": "0-7输码(023)  #退格",
    "or type it: 8 8 5, 1 0 0 0": "或输入频率: 885 / 1000",
    "Disables Background Texts": "开启后将暂停后台短信",

    # --- Brightness ---
    "BRIGHTNESS": "屏幕亮度",
    "Knob or Up/Down: change": "旋钮或上下键: 调节",
    "P1 / P2: dimmer / brighter": "P1/P2: 调暗 / 调亮",
    "OK or back: done": "OK 或返回: 完成",

    # --- Offset screen ---
    "  no TX": "  禁发",
    "VFO  auto (band plan)": "VFO 自动频段规划",
    "0-9: offset in kHz": "0-9: 输入频差(kHz)",
    "Up: +    Down: -": "上: 正差(+)  下: 负差(-)",
    "OK: save   #: list value": "OK:保存   #:恢复列表值",
    "OK: save   #: auto": "OK:保存   #:自动规划",
    "back: delete / leave": "返回: 删除 / 离开",

    # --- Bluetooth diagnostic ---
    "BLUETOOTH": "蓝牙诊断",
    "Checking the chip...": "正在检测蓝牙芯片...",
    "Chip answer:        ": "芯片响应:           ",
    "(nothing)": "(无响应)",
    "Name was:": "原名称:",
    "Name now:": "现名称:",
    "Shows as UV-32 now.": "已成功改名为 UV-32",
    "The chip did not answer.": "蓝牙芯片无响应",
    "Could not rename it.": "蓝牙改名失败",
    "Take a photo of this.": "可拍照留存调试信息",
    "Press a key.": "按任意键返回",
    "BT CHECK": "蓝牙检测",
    "OK restart  P1 power": "OK:重启  P1:开关电源",
    "P2 send AT  back: done": "P2:发AT  返回:退出",
    "Power:     ON ": "供电状态: 开启",
    "Power:     OFF": "供电状态: 关闭",
    "Chip out:  HIGH (alive) ": "芯片输出: 高电平(正常)  ",
    "Chip out:  LOW (silent) ": "芯片输出: 低电平(静默)  ",
    "Link pin:  HIGH (paired) ": "连接引脚: 高电平(已连)  ",
    "Link pin:  LOW (waiting)": "连接引脚: 低电平(等待)  ",
    "Heard:": "已收:",
    "bytes": "字节",
    "(nothing yet)": "(暂无数据)",
    "Speed:": "速率:",

    # --- GPS & Compass ---
    "Heading": "航向",
    "Move to get a heading": "移动以获取航向",
    "Waiting for a fix": "等待卫星定位",
    "My position": "手动位置",
    "Lon ": "经度",
    "Lat ": "纬度",
    "Saved: used when there is no fix": "已保存: 无定位时使用",
    "Not set": "未设置",
    "Digits type, * N/S or E/W": "数字输入, *切换南北/东西",
    "OK: next / save   #: GPS fix": "OK:下一项/保存  #:取GPS",
    "P1: clear   back: cancel": "P1:清除   返回:取消",
    "no data yet": "暂无数据",
    "searching": "搜星中",
    "Sats": "卫星数",
    "Lat": "纬度",
    "Lon": "经度",
    "Alt m": "海拔m",
    "Mph": "速度",
    "- (still)": "- (静止)",
    "Time": "时间",
    "Trip": "里程",
    "mi  P1: 0": "英里 P1:清零",
    "OK: compass   P2: my position": "OK:指南针  P2:手动位置",
    "COMPASS": "指南针",

    # --- Range Scan ---
    "Marine": "海事",
    "MilAir": "军航",
    "RANGE SCAN": "频段扫频",
    "Band": "频段",
    "1-8: listen there  back: exit": "1-8:收听频点  返回:退出",

    # --- Repeaters ---
    "all": "全部",
    "No list loaded": "未导入中继表",
    "GPS fix": "GPS已定位",
    "Last position": "上次位置",
    "Waiting for GPS": "等待GPS定位",
    "no tone": "无亚音",
    "REPEATERS": "附近中继",
    "OK: tune it in": "OK: 调入该中继",
    "P2: band   back: exit": "P2:切频段  返回:退出",

    # --- Waypoints ---
    "You have a GPS fix": "GPS已定位",
    "No GPS fix yet": "GPS尚未定位",
    "empty": "空槽",
    "saved": "已存",
    "far away": "距离过远",
    "WAYPOINTS": "GPS 航点",
    "up/down: choose": "上下键: 选择航点",
    "P2: save this spot here": "P2: 保存当前位置",
    "P1: delete   back: exit": "P1:删除   返回:退出",

    # --- Mini-games ---
    " GAME OVER  OK ": " 游戏结束  按OK ",
    "SNAKE": "贪吃蛇",
    "arrows P1 P2 steer  back exit": "方向/P1/P2控制 返回退出",
    "SCORE": "得分",
    "LIVES": "生命",
    "PAC-MAN": "吃豆人",
    "best ": "最高",
    "FLAPPY": "像素鸟",
    " press any key ": " 按任意键开始 ",
    "LINES": "消行",
    "NEXT": "下块",
    "TETRIS": "方块",
    "4 6 move": "4/6 移动",
    "2 turn": "2 旋转",
    "8 drop": "8 下落",

    # --- Memory Backup & Website Link ---
    "MEMORY BACKUP": "芯片备份",
    "Sending the memory chip": "正在通过写频线导出",
    "over the cable. Keep the": "外置闪存数据，请保持",
    "loader page open. ~4 min.": "网页打开，约需4分钟。",
    "Done. Press back.": "已完成，按返回键退出。",
    "Do not switch off.": "传输中请勿关机！",
    "and click Connect.": "点击“连接电台”。",
    "Keep the cable plugged in.": "保持写频线连接。",
    "back: stop": "返回: 断开",

    # --- TEXT (Radio Messaging) ---
    "! Not Delivered": "! 发送失败",
    "Delivered": "已送达",
    "Sending...": "发送中...",
    "Text, or OK = position": "输入消息或OK发位置",
    "OK:send #:del P1:clr P2:read": "OK发 #删 P1清 P2读",
    "MESSAGES": "无线短信",
    "now": "刚刚",
    "Sending, try": "发送重试  ",
    "of 8": "/8次",
    "Receive only here": "当前频点仅接收",
    "No transmit on this freq.": "该频率禁止发射",
    "Wait: still sending": "请稍候: 正在发送",
    "TX failed: no done flag": "发射失败: 未完成",
    "New message": "收到新短信",
    "Not confirmed": "对方未确认",
    "Message full": "消息字数已满",
    "Getting GPS position": "正在获取GPS位置",

    # --- Bluetooth OTA ---
    "Updating": "固件升级中",
    "over Bluetooth": "蓝牙无线更新",
    "Don't turn the radio off": "升级中切勿关闭电源！",
    "It restarts by itself": "完成后将自动重启",

    # --- DTMF ---
    "Heard ": "已收 ",
    "Keys send tones": "按键发送DTMF音",
    "No transmit here": "当前禁止发射",
    "0-9 * #: send that tone": "0-9 * #: 发送对应音",
    "back: exit": "返回: 退出",

    # --- Satellites ---
    "No passes loaded": "未导入卫星过境数据",
    "Waiting for GPS time": "等待GPS同步时间",
    "Next passes": "即将过境卫星",
    "NOW": "过境",
    "All past: get new ones": "数据已过期请重新导入",
    "Uplink": "上行",
    "Rises in": "即将升起",
    "Up now,": "过境中",
    "left": "剩余",
    "Pass is over": "过境已结束",
    "Point": "方位",
    "Height": "仰角",
    "deg   max": "度   最高",
    "Shift": "频偏",
    "SATELLITES": "卫星追踪",
    "OK: follow that pass": "OK: 追踪该次过境",
    "Talk button: the uplink.": "按PTT发射上行频率",
    "Listen only. Tunes itself.": "仅接收，自动多普勒修正",
    "back: pass list": "返回: 过境列表",

    # --- APRS ---
    "Call ": "呼号 ",
    "not set": "未设置",
    "Every ": "间隔 ",
    "min": "分",
    "off (OK sends)": "手动(按OK发送)",
    "GPS off": "GPS未开",
    "Sent ": "已发 ",
    "last": "上次",
    "Keys type, * deletes": "按键输入, *键删除",
    "OK: save   back: cancel": "OK:保存   返回:取消",
    "*: frequency (region)": "*: 切换地区频率",
    "OK: send now  #: callsign": "OK:立即发送  #:设呼号",
    "Transmits! Licence needed.": "将会发射! 需业余执照",
    "Set a callsign first": "请先设置呼号",
    "No fix, no position": "无GPS定位或手动位置",

    # --- App Launcher Grid (apps[].name, concise <= 4 Hanzi so tile fits 76px pitch) ---
    "RADIO": "对讲",
    "SCOPE": "频谱",
    "HUNT": "猎手",
    "SONDE": "探空",
    "SETUP": "设置",
    "RANGE": "扫频",
    "WAYPT": "航点",
    "TEXT": "短信",
    "PACMAN": "吃豆人",
    "SAT": "卫星",
    "SMETER": "信号表",
    "REPEAT": "中继",
    "COUNTER": "测频计",
    "CLOCK": "时钟",
    "TOOLS": "工具箱",
    "CHANS": "信道",
    "PAGER": "寻呼机",

    # --- Clock & Frequency Counter ---
    "No timer on this chip": "本芯片无定时器",
    "Clock": "实用时钟",
    "Stopwatch": "秒表",
    "OK: start/stop   *: reset": "OK:启停   *:清零",
    "Timer": "倒计时",
    "P1: reset": "P1: 重置",
    "back: leave (both keep going)": "返回:退出(后台继续)",
    "Counter": "频率计",
    "Key up a radio close by": "请靠近本机按发射键",
    "MHz   green: steady": "MHz  绿色表示锁定",
    "Scanning CTCSS/DCS...": "正在扫描亚音/DCS...",
    "#: start/stop  Up/Down: minutes": "#:启停 上下:改分钟",
    "OK: VFO   P2: save CH": "OK:入VFO   P2:存信道",
    "#: rescan  back: leave": "#:重测     返回:退出",
    "Copied to VFO": "已复制到VFO",
    "back: leave": "返回: 退出",

    # --- Tools submenu ---
    "No older entries": "没有更早记录",
    "Nothing heard yet": "暂无通联记录",
    "Heard": "听台日志",
    "Up/Down: older/newer  back": "上下:翻页  返回:退出",
    "Morse": "莫尔斯练习",
    "listen...": "请聆听...",
    "Set a callsign in APRS first": "请先在APRS中设置呼号",
    "Registers": "芯片寄存器",
    "Up/Down: page  OK: read  back": "上下:翻页 OK:刷新 返回",
    "Radio check": "电台体检",
    "Plug in the cable, then open": "请插好写频线后打开",
    "and click Check my radio.": "并点击检测电台",
    "Turn Bluetooth off first": "请先关闭蓝牙",
    "Sending. Back to stop.": "正在发送，按返回停止",
    "Saving...": "保存中...",
    "Heard log": "听台日志",
    "Antenna test": "天线对比",
    "Website link": "网页联机",
    "Tools": "工具箱",

    # --- Channel Manager ---
    "Channel list": "信道列表",
    "Save VFO to CH": "保存当前频率",
    "Edit channel": "编辑信道参数",
    "Rename": "重命名",
    "Delete": "删除信道",
    "Show zone": "筛选区域",
    "NAME": "信道命名",
    "CHANNELS": "信道管理",
    "Sure? OK again": "确认删除?再按OK",
    "Sure? # again": "再按#确认删除",
    "OK:tune P2:edit #:del": "OK调入 P2编辑 #删",
    "Up/Down: browse  back": "上下翻页  返回退出",
    "(Overwrite)": "(覆盖)",
    "(Empty)": "(空槽)",
    "Up/Down/P1/P2: slot": "上下/P1/P2: 选信道号",
    "0-9: jump slot   OK: next": "0-9:输槽位  OK:下一步",
    "Freq": "频率",
    "TX Allow": "允许发射",
    "P1/P2:chg  OK:save  back:cancel": "P1/P2改 OK存 返回取消",
    "#: delete   OK: save": "#:删除  OK:保存",
    "back: cancel": "返回: 取消",
    "VFO  VHF": "VFO 频段 VHF",
    "VFO  UHF": "VFO 频段 UHF",
    "Keys type digits.": "按键输入数字",
    "2 to 9: letters   0: space": "2-9:字母  0:空格",
    "*: letters": "*: 切换字母",
    "*: digits   1: . , - /": "*:数字  1:标点符号",
    "OK: open zone   back: menu": "OK:进分区列表  返回:菜单",
    "back: channel menu": "返回: 信道菜单",

    # --- POCSAG Pager (pager_app.h) ---
    "POCSAG RX": "寻呼接收",
    "PAGER SETUP": "寻呼设置",
    "Waiting for page": "等待寻呼信号...",
    "P1/P2 History": "P1/P2 历史记录",
    "OK Setup   Back": "OK 设置   返回",
    "Frequency": "接收频率",
    "Baud": "波特率",
    "Format": "编码格式",
    "Polarity": "极性",
    "Bit order": "位序",
    "Aliases": "别名表",
    "Alphanumeric": "文本",
    "Numeric": "数字",
    "Tone only": "仅提示音",
    "Inverted": "反相",
    "LSB first": "低位优先",
    "MSB first": "高位优先",
    "Open": "进入",
    "Up/Down  OK": "上下选择  OK确认",
    "Slot": "槽位",
    "Empty": "空",
    "# Delete   Back": "# 删除    返回",
    "Alias name": "别名名称",
    "Up/Down Letter": "上下键选字符",
    "P1/P2 Move  OK": "P1/P2移动  OK保存",
    "Enter Hz": "输入频率(Hz)",
    "Enter RIC": "输入RIC地址",
    "Digits + OK": "数字输入 + OK确认",
    "# Clear   Back": "# 清零    返回",

    # --- Stage 2 & Stage 3 (Scrambler / RX Filter / Scan Mode / Custom Range / CW TX / APRS RX / SSTV) ---
    "Scrambler": "语音加密",
    "RX EQ": "接收EQ",
    "TX EQ": "发射EQ",
    "Scan mode": "扫描模式",
    "Std": "标准",
    "Voice": "人声",
    "Treble": "高音",
    "Soft": "柔和",
    "Moto TPT": "摩托三连音",
    "Moto 2T": "摩托双音",
    "Kenwood": "建伍经典",
    "Icom": "艾可慕",
    "Yaesu": "八重洲",
    "Hytera": "海能达",
    "Baofeng": "宝峰经典",
    "Quansheng": "泉盛经典",
    "Apollo": "阿波罗",
    "Mario": "马里奥",
    "Trek": "星际迷航",
    "HM Chord": "黑猫和弦",
    "HEIMAOLINK": "黑猫联机写频",
    "HeiMao-UV32 PC Link": "已连接黑猫写频工具",
    "Open HeiMao-UV32 Tool": "打开黑猫写频工具",
    "HeiMao-UV32 Tool": "黑猫写频工具",
    "CO": "载波CO",
    "TO 5s": "限时5秒",
    "SE": "遇台停SE",
    "CUSTOM SCAN": "自定义扫频",
    "Start MHz:": "起始频率(MHz):",
    "End MHz:": "终止频率(MHz):",
    "Now: ": "当前: ",
    "Custom": "自定义",
    "Digits: 18-1300 MHz": "数字输入 18-1300 MHz",
    "*: clear   OK: next": "*: 清零   OK: 下一步",
    "P1/P2:band  #:custom  OK:clr": "P1/P2频段 #:自定 OK清",
    "CW Keyer": "CW 发报",
    "CW": "发报",
    "TX RF  ": "实发 ",
    "Local  ": "练习 ",
    "P1/P2: Local/TX  *: WPM": "P1/P2:练习/发射 *:语速",
    "1: CQ  2: 73  3: SOS": "1:发CQ  2:发73  3:求救",
    "OK: Drill/VVV  #: Call": "OK:听抄/测报 #:呼号",
    "PTT: Straight Key (TX)": "发射模式下按PTT直键发报",
    "TX blocked on this freq": "当前频段禁止发射",
    "APRS RX": "APRS 接收",
    "Listening 1200bps...": "监听 1200bps 信标...",
    "Up/Dn: history  *: freq": "上下:历史记录  *:切频",
    "OK: TX beacon   0: Setup": "OK:发信标   0:返回设置",
    "0: APRS RX monitor": "0: 进入 APRS 接收监听",
    "P1/P2: SSID  Up/Dn: timer": "P1/P2:SSID  上下:定时",
    "SSTV TX": "SSTV 慢扫发射",
    "Card: ": "图卡: ",
    "Call: ": "呼号: ",
    "Color Bars": "彩条+呼号",
    "Callsign": "大字呼号",
    "P1/P2: switch card": "P1/P2: 切换发射图卡",
    "OK: transmit (36s)": "OK: 开始发射 (36秒)",
    "back: stop / exit": "返回: 中止发射 / 退出",

    # --- Factory Pro UI & Categorized Menu & 2-Column Toolbox ---
    "Menu": "菜单",
    "Apps": "工具",
    "Back": "返回",
    "Clear": "清除",
    "LOCKED": "键盘已锁",
    "SCANNING": "扫描中",
    "MONITOR": "监听中",
    "REVERSE": "倒频模式",
    "ALL TX": "全频发射",
    "WIDE TX": "宽频发射",
    "HAM TX": "业余发射",
    "TX OFF": "禁止发射",
    "RX ONLY": "仅接收",
    "FM WATCH": "FM守候中",
    "Type 1000-1300": "输1000-1300MHz",
    "DUAL WATCH": "双频守候已开",
    "STANDBY": "副频待机",
    "Monitor on": "监听已开启",
    "Monitor off": "监听已关闭",
    "RF": "常用",
    "Pro": "增强",
    "Snd": "音频",
    "Sys": "系统",
    "Keys": "按键",
    "P1 Short": "P1 短按",
    "P1 Long": "P1 长按",
    "P2 Short": "P2 短按",
    "P2 Long": "P2 长按",
    "SK1 Short": "上侧短按",
    "SK1 Long": "上侧长按",
    "SK2 Short": "下侧短按",
    "SK2 Long": "下侧长按",
    "Back Short": "返回短按",
    "Back Long": "返回长按",
    "* Short": "*键短按",
    "* Long": "*键长按",
    "# Short": "#键短按",
    "# Long": "#键长按",
    "OK Long": "OK 长按",
    "Reset Keys": "恢复默认按键",
    "VFO/CH": "频/信切换",
    "A/B": "A/B切换",
    "FM Radio": "FM收音机",
    "TX Power": "切换功率",
    "Dual": "双频守候",
    "Reverse": "倒频REV",
    "Lock": "锁键盘",
    "Chans": "信道管理",
    "Scope": "实时频谱",
    "Range": "频段扫频",
    "Pager": "寻呼机",
    "S-Meter": "精密S表",
    "Night Blue": "暗夜蓝",
    "BF Classic": "宝峰经典",
    "Tactical": "战术军绿",
    "Daylight": "白昼护眼",
    "Amber": "琥珀夜视",
    "*/#: Tab  0-9: Jump  Back": "*/#切类 0-9直达 返回存",
    "OK/P1/P2: Change   Back: Save": "OK/P1/P2修改  返回保存",
    "Toolbox": "实用工具箱",
    "OK: Open": "OK:打开",
    "P1/P2: Page": "P1/P2翻页",
    "Back: Exit": "返回:退出",

    # --- Step / Squelch popup ---
    "Step ": "步进 ",
    "UV-32 RADIO": "UV-32 对讲机",
}


def encode_gb2312_c(text: str) -> str:
    """Encode UTF-8 text into C string literal content using GB2312 hex escapes.

    Validates every multi-byte char is inside WXHZ zones (0xA1, 0xA3, 0xB0..0xF7).
    """
    raw = text.encode("gb2312")
    out = []
    i = 0
    n = len(raw)
    while i < n:
        b = raw[i]
        if b < 0x80:
            ch = chr(b)
            if ch == "\\":
                out.append("\\\\")
            elif ch == '"':
                out.append('\\"')
            else:
                out.append(ch)
            i += 1
        else:
            if i + 1 >= n:
                raise ValueError(f"Truncated GB2312 in {text!r}")
            b0, b1 = raw[i], raw[i + 1]
            ok = (0xA1 <= b1 <= 0xFE) and (b0 in (0xA1, 0xA3) or (0xB0 <= b0 <= 0xF7))
            if not ok:
                ch = raw[i : i + 2].decode("gb2312")
                raise ValueError(f"Char {ch!r} (GB2312 {b0:02X}{b1:02X}) in {text!r} is outside WXHZ font pack!")
            # Use 3-digit octal escape (\241..\376) which always terminates after 3 digits,
            # avoiding hex-escape greediness and Clang -Wstring-concatenation warnings.
            out.append(f"\\{b0:03o}\\{b1:03o}")
            i += 2
    return "".join(out)


def preprocess_c(src_text: str) -> tuple[str, int, set[str]]:
    """Replace exact C string literals matching TRANSLATIONS without touching comments or #include."""
    # Pre-encode and validate all translations first
    encoded = {k: encode_gb2312_c(v) for k, v in TRANSLATIONS.items()}
    used = set()
    replaced_count = 0

    # Tokenize C comments, #include lines, and string literals in a single pass
    token_re = re.compile(
        r'(/\*.*?\*/|//[^\n]*|^[ \t]*#include[ \t]+"[^"]*"|"((?:\\.|[^"\\])*)")',
        re.S | re.M,
    )

    def repl(m: re.Match) -> str:
        nonlocal replaced_count
        lit = m.group(2)
        if lit is None:
            return m.group(0)
        # Never translate protocol/serial/BLE/speech call arguments
        line_start = src_text.rfind("\n", 0, m.start()) + 1
        prefix = src_text[line_start : m.start()]
        if re.search(r"\b(puts_|bt_line|say|speak|at_cmd)\s*\([^)]*$", prefix):
            return m.group(0)
        if lit in encoded:
            used.add(lit)
            replaced_count += 1
            return '"' + encoded[lit] + '"'
        return m.group(0)

    out = token_re.sub(repl, src_text)
    return out, replaced_count, used


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    src_path = sys.argv[1] if len(sys.argv) > 1 else os.path.join(here, "main.c")
    dst_path = sys.argv[2] if len(sys.argv) > 2 else os.path.join(here, "main_zh.c")

    src = open(src_path, encoding="utf-8").read()
    out, count, used = preprocess_c(src)

    # Also localize pager_app.h -> pager_app_zh.h
    pager_src = os.path.join(here, "pager_app.h")
    pager_dst = os.path.join(here, "pager_app_zh.h")
    if os.path.exists(pager_src):
        p_out, p_cnt, p_used = preprocess_c(open(pager_src, encoding="utf-8").read())
        with open(pager_dst, "w", encoding="utf-8", newline="\n") as pf:
            pf.write(p_out)
        out = out.replace('#include "pager_app.h"', '#include "pager_app_zh.h"')
        count += p_cnt
        used |= p_used

    unused = sorted(set(TRANSLATIONS.keys()) - used)

    with open(dst_path, "w", encoding="utf-8", newline="\n") as f:
        f.write(out)

    # Stats on unique Chinese characters used
    hanzi = sorted({ch for v in TRANSLATIONS.values() for ch in v if ord(ch) >= 0x80})
    en_bytes = sum(len(k) for k in used)
    zh_bytes = sum(len(TRANSLATIONS[k].encode("gb2312")) for k in used)
    print(f"Generated {dst_path}")
    print(f"  Dictionary entries: {len(TRANSLATIONS)}, Matched keys: {len(used)}, Total literal replacements: {count}")
    print(f"  Unique non-ASCII chars validated in WXHZ: {len(hanzi)}")
    print(f"  String payload delta: {en_bytes} B (EN) -> {zh_bytes} B (ZH GB2312), diff = {zh_bytes - en_bytes:+d} B")
    if unused:
        print(f"  WARNING - unused dictionary keys ({len(unused)}): {unused}")


if __name__ == "__main__":
    main()
