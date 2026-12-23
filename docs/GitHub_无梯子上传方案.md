# GitHub 无梯子上传方案（2026-12-23 实测）

本文件只讨论 GitHub 官方域名/设施，**不涉及任何非 GitHub 网站**。

## 本次环境实测

- 关闭代理时，直接 HTTPS 访问 `api.github.com` / `github.com` 失败（curl exit 35/7；校园网直连不可用）。
- `ssh.github.com:443` **TCP 可达**，并已完成 SSH 握手（无密钥时返回 `Permission denied (publickey)`，说明网络层已通）。
- 因此后手不用 VPN 的方案是：**GitHub SSH over port 443**（GitHub 官方支持，`https://docs.github.com/.../using-ssh-over-the-https-port`，同属 github.com 文档域）。

## 一次性设置（约 2 分钟）

1. 在 PowerShell 生成 SSH key（若 `~/.ssh/id_ed25519` 不存在）：

   ```powershell
   if (-not (Test-Path "$HOME\.ssh\id_ed25519")) {
     ssh-keygen -t ed25519 -C "eightlao@github" -f "$HOME\.ssh\id_ed25519" -N ""
   }
   Get-Content "$HOME\.ssh\id_ed25519.pub"
   ```

2. 把打印出来的 `.pub` 公钥粘贴到 GitHub：登录 github.com → Settings → SSH and GPG keys → New SSH key。**只粘贴 `.pub` 公钥，绝不泄露 `id_ed25519` 私钥。**
3. 写 `$HOME\.ssh\config`（可在记事本编辑）：

   ```text
   Host github.com
     HostName ssh.github.com
     Port 443
     User git
     IdentityFile ~/.ssh/id_ed25519
   ```

4. 打开本仓库的 GitHub Desktop（本地目录 `Documents\GitHub\弱智diy海克斯`）→ Repository settings → Remote → 把 origin 改成：

   ```text
   ssh://git@ssh.github.com:443/eightlao/-diy-.git
   ```

   或命令行（在仓库目录里）：

   ```powershell
   git remote set-url origin ssh://git@ssh.github.com:443/eightlao/-diy-.git
   ssh -T -p 443 git@ssh.github.com
   ```

   看到 `Hi eightlao! You've successfully authenticated...` 即成功。

5. 之后合盖 VPN/代理关闭，直接 GitHub Desktop 点 **Push origin**，或 `git push` 即可；不需要梯子。

## 备用方案

- 手机热点（仅访问 GitHub）下，可暂时切回 GitHub HTTPS origin 并点 GitHub Desktop 的 Push；或
- 在 github.com 网页端上传少量文件（不适合本仓 2700+ 文件的初传）；或
- 直接用 GitHub 网页的 "Add file → Upload files" 只修改小文件。

## 日常更新流程（无梯子）

1. 在 `Documents\GitHub\弱智diy海克斯` 更新/复制源文件（或 `git pull`）。
2. 打开 GitHub Desktop，检查 Changes → 写 Commit summary → **Commit to main**。
3. 点击 **Push origin**；若 SSH 已配好，不启动 VPN 也能上传。
4. 在 GitHub 网页确认最新 commit 和 Actions 状态。
