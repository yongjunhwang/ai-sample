# Unity + Blender AI 작업 공간

AI tool(`antigravity`)로 Unity와 Blender를 연결해 작업합니다. 기본 샘플로 unity 2022.3.3 및 blender 5.23 에 mcp 연결을 한 상태 입니다.

## 기본 준비사항

- unity, blender, git, ai tool(antigravity) 을 설치한다.
- 개발만 하거나, 디자인만 하려면 unity, blender 중 하나를 생략해도 무방하다.

## 폴더

###### git 에서 프로젝트 다운로드를 하는 경우 

- git 에서 프로젝트를 다운로드 한다.
- downloads/ 경로에 ai-sample/ 이라는 이름으로 압축을 푼다

###### git 에서 프로젝트 clone 하는 경우 

- downloads/ 경로에 ai-sample/ 이라는 이름으로 clone 한다.

###### 폴더 설명

- 해당 폴더 아래에는 다음의 디렉토리가 존재한다
- `development/`: Unity 프로젝트. Unity Hub에서 이 폴더를 엽니다.
- `design/`: Blender 와 ai 연결한 샘플.
- 각 디렉토리에 현재 샘플을 지우고 작업하던 항목들을 옮겨서 올려 사용 가능합니다.

## 접속 및 동작 준비 시작

### git 설치

##### 윈도우

1. 인터넷에서 다음의 주소에 접속합니다 [ https://git-scm.com/install/windows ]
2. 화면 위쪽에 있는 "Click here to download" 글자를 클릭해 설치 파일을 내려받습니다. (보통 Git-2.xx.x-64-bit.exe 같은 파일이 받아집니다.)
3. 다운로드 폴더에서 방금 받은 파일을 더블클릭해 실행합니다.
4. 설치 창이 뜨면 중간에 나오는 복잡한 영어 옵션들은 건드리지 말고, 계속 오른쪽 아래의 Next 버튼만 여러 번 누릅니다.
5. 마지막에 Install 버튼을 누르고, 설치가 끝나면 Finish를 누르면 완료됩니다

##### macOS

1. 키보드에서 Command(⌘) + 스페이스바를 동시에 누릅니다.
2. 화면 가운데 검색창(Spotlight)이 뜨면 터미널이라고 입력하고 Enter(리턴) 키를 누릅니다.
3. 검은색이나 흰색 네모 창이 하나 뜨는데, 그곳에 아래 글자를 그대로 복사해서 붙여넣고 Enter를 누릅니다.
```text
xcode-select --install
```
4. 그러면 화면에 "명령어 라인 개발자 도구를 설치하겠습니까?"라는 안내 창이 뜹니다.
5. 마우스로 설치 버튼을 누르고, 약관 창이 나오면 동의를 누른 뒤 설치가 끝날 때까지 기다리면 완료됩니다.


### uv 설치

[uv 설치하기 참고자료](https://docs.astral.sh/uv/getting-started/installation/)

윈도우 에서는
- Win 키를 누르거나 화면 아래 시작 버튼을 클릭합니다.
- PowerShell 또는 Windows PowerShell을 입력합니다.
- 검색된 Windows PowerShell을 선택해 실행합니다.
- powershell 에서는 다음 명령어를 입력한다.
```powershell
winget install --id astral-sh.uv -e
```

MacOS 에서는 
- 화면 아래쪽 바에서 로켓 모양 아이콘인 Launchpad(런처패드)를 클릭합니다.
- 맨 위 검색창에 `termianl` 이라고 입력해 터미널을앱을 실행합니다.
- 다음의 명령어 입력하여 설치합니다.
```
curl -LsSf https://astral.sh/uv/install.sh | sh
```

### uv 설치가 되지 않을때

윈도우에서 `winget`으로 uv가 설치되지 않으면, 저장소에 포함된 `uv-windows.zip`으로 직접 설치합니다. zip 안에는 `uv.exe`, `uvw.exe`, `uvx.exe` 세 파일이 들어 있습니다.

1. `uv-windows.zip`을 마우스 오른쪽 버튼으로 클릭해 **모두 압축 풀기**를 선택합니다.
2. 압축을 푼 `uv.exe`, `uvw.exe`, `uvx.exe` 세 파일을 모두 선택해 복사(`Ctrl+C`)합니다.
3. 키보드에서 `Win + R`을 누르고 다음 주소를 입력한 뒤 Enter를 누릅니다.
   ```text
   %LOCALAPPDATA%/Microsoft/WindowsApps
   ```
4. 열린 폴더에 붙여넣기(`Ctrl+V`)합니다. 이 폴더는 Windows가 이미 PATH로 잡아 둔 곳이라 따로 설정할 것이 없습니다.
5. 열려 있는 PowerShell, Unity, Blender, ai tool(`antigravity`)을 모두 종료하고 새로 실행합니다.
6. 새 PowerShell에서 `uv --version`을 입력해 버전이 나오면 완료입니다.


### 모두 설치 이후

git 이나 uv 등 일부가 연동이 안되어 있을 수 있어 컴퓨터를 한번 재부팅 하면 좋다. 
추후 `git 이 없다.` 혹은 `uv 가 없다.` 라는 에러가 나오면 재부팅을 한번 해보면 좋다.


### unity
1. Unity Hub 를 연다
2. 왼쪽 목록의 `설치` 으로 들어가 본다
4. 현재 2022.3.62f1 버전이 설치되어 있는지 확인한다.
5. 해당 버전이 없으면 설치한다
   (만약 해당 버전의 길이가 너무 길다고 나오면 unity hub 의 설정(톱니바퀴) `설정 > 설치` 경로의 설치, 다운로드를 C://install, C://download 으로 설정하면 된다)
   참고) 버전 설치방법 -> unity hub 왼쪽의 `설치` 버튼을 누른다. -> `사전 릴리스` 를 선택하고 `에디터 선택` 을 선택한다 -> `아카이브` 으로 들어간다 -> 버전을 `2022` 로 설정하고 목록에서 2022.3.62f1 의 `설치` 버튼을 누른다. -> 체크표시를 모두 해제하고 `설치` 버튼을 누른다. -> 설치가 완료되기를 기다린다.  
6. 왼쪽 목록의 `프로젝트` 란에 들어간다
7. 프로젝트를 추가한다. unity hub 에서 오른쪽 위의 `추가 > 디스크에서 프로젝트 추가` 를 선택한다
8. downloads 경로 내에 `ai-sample/development` 디렉토리를 선택한다
9. 우리가 선택한 프로젝트가 unity hub 의 목록에 추가된지 확인한다.
10. 추가되었으면 해당 프로젝트를 클릭하여 프로젝트를 실행한다. (만약 자동 실행되어 있으면 클릭은 생략한다)
11. Unity 프로젝트를 열고 패키지 로딩을 기다립니다.
12. 프로젝트를 실행하면, `MCP for unity Setup` 이라는게 출력된다.
13. `Next` 버튼을 누른다
14. **Window > MCP for Unity > Toggle MCP Window** 에 들어갑니다.

   ![Toggle MCP Window 메뉴](images/unity_mcp1.png)

11. **Transport**는 `HTTPLocal`, **HTTP URL**은 `http://127.0.0.1:8080`으로 두고 **Start Server → Connect** 후 `Session Active`를 확인합니다. 사용하는 CLI는 **Client Configuration**에서 **Configure**를 누릅니다.

   ![MCP for Unity 창](images/unity_mcp2.png)

### blender
1. Blender 를 실행한다.
2. Blender에서 왼쪽 위의 `file > open` 버튼을 누른다.
3.  downloads 경로 내에 `ai-sample/design/work.blend`를 열고 로딩을 기다립니다.
4. `edit > Preferences > Systeem` 으로 들어가 Online Access 버튼을 체크합니다.
5. `edit > Preferences > AddOn` 으로 들어가 mcp 서버가 설치되어 있는지 확인합니다.
6. 설치되어 있지 않으면 `supplement/addon.py` 를 통해 설치합니다
Add-on 화면에서 오른쪽 상단의 화살표를 선택하여 Install from Disk 를 선택합니다.
`supplement/addon.py` 를 선택합니다.
이후 `MCP for blender` 가 생성된 것을 확인합니다.

7. blender 화면에서 `n` 버튼을 눌러 오른쪽 바에서 MCP 애드온 서버를 확인합니다.

   ![MCP for Unity 창](images/blender_mcp1.png)

8. 가장 상단에서 Connected ... 라고 되어있으면 연결된 상태입니다.
9. 연결이 되지 않아 있으면, Connect to MCP Server 버튼을 눌러 Connected 상태가 되는것을 확인합니다.


### ai tool (`Antigravity`)

1. Antigravity 를 설치하여 준비합니다.

### 기본 주소:

- Unity: `http://localhost:8080/mcp`
- Blender: `http://127.0.0.1:9876` (TCP, HTTP 주소 아님)


## 작업 시작

### AI tool(`antigravity`) 시작 및 프로젝트 설정

저장소 루트에서 ai tool (`antigravity`) 을 실행하고 작업을 요청합니다. <br>
해당 git 에서 다운받은 디렉토리에 프로젝트를 시작한다.

![File > Open Folder1](images/antigravity_folder1.png)

![File > Open Folder2](images/antigravity_folder2.png)

![File > Open Folder3](images/antigravity_folder3.png)

(참고사항)
- 루트에서 시작: Unity / Blender 전부 제어
- `development/`에서 시작: Unity 제어.
- `design/`에서 시작: Blender 제어.

### unity, blender 연결 

- 대화를 시작하기 전 ai tool (`antigravity`) 에서 메세지 입력 오른쪽 아래의 선택버튼을 클릭한다.
- 여기에서 turbo 를 선택하여 동작마다 동의를 요청하지 않고 자동으로 yes 가 되도록 한다.
- ai tool (`antigravity`) 에서 대화를 시작한다.

![세션 시작](images/antigravity_session1.png)

![세션 연결](images/antigravity_session2.png)

- 대화에 맞추어서 unity, blender 에 연결한다.
- 첫 대화라면 그에 맞춘 mcp 를 자동으로 설치하도록 된다. 모두 allow 하여 설치 및 연결을 승인한다.

![mcp 승인](images/antigravity_allow.png)

- 두번째 접속 이후라면 mcp 는 이미 설치된 상태라서 unity 혹은 blender 에 연결을 기다힌다.
- `준비되었습니다.` 가 나오면 연결 확인 완료입니다. 
- `실패했습니다.` 가 나오면 연결이 최소되었습니다. 취소된 이유가 나오는데, 나오는 이유에 맞추어 연결을 조정합니다. 
- 준비가 된 이후에는 개발을 진행합니다.

## 개발/디자인 시작

이후에는 claude code 및 codex 통해 대화형으로 AI 기능을 활용할 수 있습니다.<br>
이를테면 "blender 에서 귀여운 곰인형 만들어줘", "doll.fbx 가 하늘에서 떨어지는 샘플 scene 만들어줘" 등 으로 진행도 가능합니다. <br>
이때 ai 는 unity, blender 를 직접 제어하며 3D 캐릭터를 만들거나 unity 기능을 만들어 직접 디자인/개발 작업을 진행할 수 있습니다.


# 처음부터 MCP 설정하기

같은 PC에서 Unity·Blender와 CLI를 구성하는 기준입니다. 이미 설치했다면 서버 시작과 연결 확인만 하면 됩니다. 아래 Claude는 **Claude Code** 기준입니다.

## 1. 준비

- Unity, Blender, 사용할 CLI(Codex 또는 Claude Code)를 설치하고 로그인합니다.
- 현재는 Codex, Claude Code 기준이었는데 qwen code, glm 등을 활용해도 유사하게 사용 가능합니다.
- 추가적으로 uv 툴을 설치한다.

## 2. 프로그램 설치

### uv 설치 안내

[uv 설치하기 참고자료](https://docs.astral.sh/uv/getting-started/installation/)

#### MacOS, linux (혹은 window WSL2)

다음중 하나를 선택해서 설치한다.

curl 명령어 활용
```
curl -LsSf https://astral.sh/uv/install.sh | sh
```

wget 명령어 활용
```
wget -qO- https://astral.sh/uv/install.sh | sh
```

pip 명령어 활용
```
pip install 활용
```

#### Windows

윈도우 에서는 다음의 항목중 하나를 실행한다.

실행창을 검색하여 powershell 혹은 cmd 을 실행하여 다음을 실행한다.
```powershell
winget install --id astral-sh.uv -e
```

pip 명령어 활용
```
pip install 활용
```

## 3. MCP 설정

### 1. Unity: 패키지 설치 → 서버 시작

1. Unity Hub에서 기존 프로젝트를 열거나 새 프로젝트를 만듭니다.
2. **Window > Package Manager > + > Add package from git URL…**을 선택합니다.
3. 아래 주소를 붙여 넣고 **Add**를 누른 뒤 설치·컴파일을 기다립니다.

   ```text
   https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main
   ```

4. **Window > MCP for Unity**를 엽니다. 연결 방식을 **HTTP / Local**로 두고 **HTTP URL**을 `http://localhost:8080`으로 설정합니다.
5. **Start Server**로 HTTP 서버를 실행한 뒤 **Connect**로 Unity를 연결합니다. 버전에 따라 연결 버튼이 **Start Session** 또는 Bridge 시작으로 표시될 수 있습니다.
6. 서버 실행·Unity 연결 상태를 확인합니다. CLI에 등록할 주소는 끝에 `/mcp`를 붙인 **`http://localhost:8080/mcp`**입니다.

설치 기준: [MCP for Unity](https://github.com/CoplayDev/unity-mcp). `#main`은 최신 코드를 설치하므로 메뉴 이름은 버전에 따라 조금 다를 수 있습니다.

### 2. Blender: 애드온 설치 → 서버 시작

1. 다음 중 하나를 내려받습니다.
   - Blender 5.1 이상: [Blender Lab MCP v1.0.3 (mcp-1.0.3.zip)](https://projects.blender.org/lab/blender_mcp/releases/download/v1.0.3/mcp-1.0.3.zip?repository=https%3A%2F%2Flab.blender.org%2F&blender_version_min=5.1.0) — zip 그대로 사용합니다.
   - 그 외: [MCP for Blender의 addon.py](https://github.com/ahujasid/mcp-for-blender/blob/main/addon.py)를 열고 **Download raw file**로 저장합니다.
2. Blender에서 **Edit > Preferences > Add-ons > 오른쪽 위 메뉴 > Install from Disk…**로 내려받은 파일(`mcp-1.0.3.zip` 또는 `addon.py`)을 선택합니다. 구버전은 **Install…** 버튼을 사용합니다.
3. 설치된 **MCP for Blender**(구버전: **Blender MCP**)를 체크해 활성화합니다.
4. 작업할 `.blend` 파일을 열고, **3D Viewport 위에 마우스를 둔 상태로 `N`**을 누릅니다.
5. 오른쪽 **MCP for Blender / BlenderMCP** 탭에서 포트 `9876`을 확인하고 **Start MCP Server**(구버전: **Connect to Claude**)를 누릅니다. 이미 실행 중이면 그대로 둡니다.

`127.0.0.1:9876`은 애드온의 **TCP 포트**입니다. CLI는 아래의 `uvx` 서버를 통해 접속합니다. [설치 안내](https://github.com/ahujasid/mcp-for-blender#installing-the-blender-addon)

### 3. Codex / Claude Code: MCP 등록

저장소 루트의 터미널에서 **사용할 CLI 명령만** 실행합니다. MCP 기능은 CLI에 내장되어 있으므로 별도 확장 설치 없이 서버를 등록하면 됩니다.

**Codex**

```bash
codex mcp add unityMCP --url http://localhost:8080/mcp
codex mcp add blender -- uvx mcp-for-blender
```

**Claude Code**

```bash
claude mcp add --transport http --scope user unityMCP http://localhost:8080/mcp
claude mcp add --transport stdio --scope user blender -- uvx mcp-for-blender
```

Blender의 새 설치용 패키지명은 `mcp-for-blender`입니다. 기존 `uvx blender-mcp` 설정도 지원됩니다

## 4. (Optional) 사용하기 편항 항목들 설치

### 1. MCP 참고사항

Blender의 새 설치용 패키지명은 `mcp-for-blender`입니다. 기존 `uvx blender-mcp` 설정도 지원됩니다.

등록 후 CLI를 새로 실행하고 **“Unity와 Blender의 현재 씬 이름을 조회해줘”**처럼 조회를 하여 확인할 수 있습니다.

명령 참고: [Codex MCP](https://developers.openai.com/codex/mcp), [Claude Code MCP](https://code.claude.com/docs/en/mcp).


### 2. 기본 포트 변경하기

**Unity: 8080 → 8081 예시**>

1. **Window > MCP for Unity**에서 Unity 연결과 HTTP 서버를 중지합니다.
2. **HTTP URL**을 `http://localhost:8081`로 바꾸고 **Start Server → Connect**를 다시 누릅니다.
3. 사용하는 CLI에서 기존 등록을 지우고 새 주소로 등록합니다.

```bash
# Codex 사용 시
codex mcp remove unityMCP
codex mcp add unityMCP --url http://localhost:8081/mcp

# Claude Code 사용 시
claude mcp remove --scope user unityMCP
claude mcp add --transport http --scope user unityMCP http://localhost:8081/mcp
```

**Blender: 9876 → 9877 예시**

1. `N > MCP for Blender / BlenderMCP`에서 서버를 중지합니다.
2. **Port**를 `9877`로 바꾸고 서버를 다시 시작합니다.
3. CLI 등록에도 같은 포트를 지정합니다. `BLENDER_PORT`는 `uvx` 서버가 Blender에 접속할 때 사용할 값입니다.

```bash
# Codex 사용 시
codex mcp remove blender
codex mcp add blender --env BLENDER_PORT=9877 -- uvx mcp-for-blender

# Claude Code 사용 시
claude mcp remove --scope user blender
claude mcp add --transport stdio --scope user --env BLENDER_PORT=9877 blender -- uvx mcp-for-blender
```

cluade code 는 설정후 재시작 해야 합니다.<br>
포트 설정 근거: [서버 연결 설정](https://github.com/ahujasid/mcp-for-blender#environment-variables).

----

# 자주 발생하는 문제 및 해결

- 도구 없음: MCP 등록·서버 실행 상태 확인 후 CLI 세션 재시작.
- Unity 응답 없음: HTTP 서버·Bridge·Console 오류 확인.
- Blender 응답 없음: 애드온 활성화·서버 시작·호스트와 포트 확인.
- 다른 프로젝트 연결: Unity `projectRoot` 또는 Blender 파일의 실제 경로 확인.
- 주소 변경: MCP 설정도 변경하고 새 세션에서 재검증.
