import React from 'react';
import { ActivityIndicator, View } from 'react-native';
import { NavigationContainer } from '@react-navigation/native';
import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { createBottomTabNavigator } from '@react-navigation/bottom-tabs';
import { SafeAreaProvider, useSafeAreaInsets } from 'react-native-safe-area-context';
import { StatusBar } from 'expo-status-bar';
import Toast from 'react-native-toast-message';

import { AuthProvider, useAuth } from './src/auth/AuthContext';
import LoginScreen from './src/screens/LoginScreen';
import OrdersScreen from './src/screens/OrdersScreen';
import OrderDetailScreen from './src/screens/OrderDetailScreen';
import AddOrderScreen from './src/screens/AddOrderScreen';
import CustomersScreen from './src/screens/CustomersScreen';
import CustomerFormScreen from './src/screens/CustomerFormScreen';
import ServicesScreen from './src/screens/ServicesScreen';
import ServiceFormScreen from './src/screens/ServiceFormScreen';
import { Icon, IconName, colors } from './src/components/ui';
import ProfileMenu from './src/components/ProfileMenu';
import { useGlobalNotifications } from './src/realtime';

const Stack = createNativeStackNavigator();
const Tabs = createBottomTabNavigator();

const tabIcons: Record<string, IconName> = {
  Orders: 'file-text',
  Services: 'package',
  Customers: 'users',
};

function MainTabs() {
  // Urutan & layar awal sama dengan web: Pesanan, Layanan, Pelanggan (rute "/" = Pesanan)
  return (
    <Tabs.Navigator
      initialRouteName="Orders"
      screenOptions={({ route }) => ({
        tabBarActiveTintColor: colors.primary,
        tabBarInactiveTintColor: colors.muted,
        tabBarIcon: ({ color }) => <Icon name={tabIcons[route.name]} size={22} color={color} />,
        headerRight: () => <ProfileMenu />, // satu header bersama untuk semua tab
      })}
    >
      <Tabs.Screen name="Orders" component={OrdersScreen} options={{ title: 'Pesanan' }} />
      <Tabs.Screen name="Services" component={ServicesScreen} options={{ title: 'Layanan' }} />
      <Tabs.Screen name="Customers" component={CustomersScreen} options={{ title: 'Pelanggan' }} />
    </Tabs.Navigator>
  );
}

function Root() {
  const { ready, signedIn } = useAuth();
  useGlobalNotifications(signedIn); // satu langganan di root untuk semua layar

  if (!ready) {
    return (
      <View style={{ flex: 1, justifyContent: 'center' }}>
        <ActivityIndicator color={colors.primary} />
      </View>
    );
  }

  return (
    <NavigationContainer>
      <Stack.Navigator>
        {signedIn ? (
          <>
            <Stack.Screen name="Main" component={MainTabs} options={{ headerShown: false }} />
            <Stack.Screen name="OrderDetail" component={OrderDetailScreen} options={{ title: 'Detail Pesanan' }} />
            <Stack.Screen name="AddOrder" component={AddOrderScreen} options={{ title: 'Tambah Pesanan' }} />
            <Stack.Screen name="CustomerForm" component={CustomerFormScreen} options={{ title: 'Pelanggan' }} />
            <Stack.Screen name="ServiceForm" component={ServiceFormScreen} options={{ title: 'Layanan' }} />
          </>
        ) : (
          <Stack.Screen name="Login" component={LoginScreen} options={{ headerShown: false }} />
        )}
      </Stack.Navigator>
    </NavigationContainer>
  );
}

/* Toast muncul tepat di bawah header supaya tidak menutupi avatar/judul. */
function AppToast() {
  const insets = useSafeAreaInsets();
  return <Toast topOffset={insets.top + 56 + 8} />;
}

export default function App() {
  return (
    <SafeAreaProvider>
      <AuthProvider>
        <Root />
        <StatusBar style="auto" />
        <AppToast />
      </AuthProvider>
    </SafeAreaProvider>
  );
}
