# GitHub 无梯子上传方案（2026-12-23 实测并已配置）

本文件只讨论 GitHub 官方域名/设施，不涉及任何非 GitHub 网站。

## 结论：现在这台电脑已经可以不用 VPN 直接上传这个库

在当前校园网下：
- `github.com` / `api.github.com` / `ssh.github.com` 的 **DNS 会被污染**（本轮实测解析到 Facebook IP，如 `199.59.148.9`、`66.220.148.145`）。所以只写域名不行。
- **直连 GitHub 官方 IP 的 443 端口是通的**（GitHub API `https://api.github.com/meta` 的 `git` 地址段，本轮用了 `140.82.112.35:443` 的 SSH）；用 GitHub **SSH over 443** 成功完成了推送（commit `d032a8d`），不经过 VPN/代理。
- 已给本仓库加了一个**仅本仓库可写的 Deploy Key**（标题 `diy-github-no-vpn-20261223`，ed25519）。私钥在本机 `.ssh/diy_github_deploy`，不出现在仓库里；不需要时可在 GitHub 仓库 Settings → Deploy keys 一键删除。

## 已配置好的东西（之后直接用 GitHub Desktop 即可）

- 仓库 remote：`git@github.com:eightlao/-diy-.git`（已从 HTTPS 改为 SSH）
- 仓库本地 `core.sshCommand`：

  ```text
  C:/Windows/System32/OpenSSH/ssh.exe -F C:/Users/<用户名>/.ssh/config -o BatchMode=yes -o StrictHostKeyChecking=accept-new
  ```

- `C:\Users\<用户名>\.ssh\config` 的 github.com 段：

  ```text
  Host github.com
    HostName 140.82.112.35
    Port 443
    User git
    IdentityFile ~/.ssh/diy_github_deploy
    IdentitiesOnly yes
  ```

- 验证（无 VPN）：`ssh -T git@github.com` 应显示 `Hi eightlao/-diy-! You've successfully authenticated...`；`git ls-remote origin HEAD` 正常返回 `d032a8d...`。
- 已验证：不带代理的 `git fetch origin` 与 `git push` 成功。**GitHub Desktop 的日常 Commit / Push 会复用本仓库的 core.sshCommand 与 SSH remote。**

## 日常使用（不用梯子）

1. 关闭 VPN/系统代理（不用改系统网络设置）。
2. 打开 GitHub Desktop → 本仓库（本地 `Documents\GitHub\弱智diy海克斯`）。
3. 改完文件 → Changes → 写 Commit summary → **Commit to main**。
4. 点 **Push origin**（内置 Push 通过 SSH 443 直连 GitHub）。

如果 GitHub Desktop 提示主机指纹/无法连接：先在 PowerShell 跑一次 `git fetch origin` 与 `ssh -T git@github.com`；仍失败时按下面换 IP。

## IP 变化时怎么换（仍然不用梯子）

1. 用手机热点或当前能用的 GitHub API，访问 `https://api.github.com/meta` → 找 `"git"` 数组里的 IP 段（GitHub 官方公布）。可用 PowerShell：

   ```powershell
   (Invoke-RestMethod "https://api.github.com/meta").git
   ```

2. 在其中挑一个能通 443 的地址（本轮实测 140.82.112.35/36 可 SSH）。只改 `~/.ssh/config` 的 `HostName`，其余不动：

   `HostName 140.82.112.35` → `HostName 140.82.112.36`（或其它官方段地址）
3. `ssh -T git@github.com` 看到成功问候后，再回 GitHub Desktop Push。

## 可选：把公钥/自动登录重做

若换电脑：把本机公钥 `~/.ssh/diy_github_deploy.pub` 加到 GitHub 仓库 Settings → Deploy keys（勾 **Allow write access**），照上面的 `.ssh/config` 配好即可。**私钥绝不提交/外发。**

## 另一种备用（未作为主方案）

- 手机热点下，如果当时没开代理也能打开 GitHub 的 HTTPS（本轮不行，DNS/直连 HTTPS 失败，只有 IP:443 SSH 通），GitHub Desktop 的 HTTPS 方式也能上传。
- 只在网页端改少量文件：github.com → 仓库 → Add file → Upload files；不适合初次 2700+ 文件。
