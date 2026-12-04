#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
KMOD_DIR="$SCRIPT_DIR/kernel_module"

if [ ! -d "$KMOD_DIR" ]; then
    echo "Error: kernel_module directory not found at $KMOD_DIR"
    exit 1
fi

echo "Building legion_laptop kernel module..."
make -C "$KMOD_DIR"

echo "Installing legion_laptop kernel module..."
make -C "$KMOD_DIR" install
depmod -a

echo "Enabling auto-load on boot (/etc/modules-load.d/legion_laptop.conf)..."
mkdir -p /etc/modules-load.d
echo "legion_laptop" > /etc/modules-load.d/legion_laptop.conf

echo "Loading legion_laptop..."
modprobe legion_laptop

echo "Done! legion_laptop is installed and loaded."
